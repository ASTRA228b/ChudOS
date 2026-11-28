// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries.Notifications;
using ChudOS.Mods.Rig;
using ChudOS.Stuff;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;
using PhotonRoom = Photon.Realtime.Room;

namespace ChudOS.Mods.Settings;

internal sealed class SharedMenuPresence : MonoBehaviour
{
    private const string OpenKey = "chudos.menu.open.v1";
    private const string HandsKey = "chudos.hands.v1";
    private const byte HandsEvent = 173;
    private const string WindowName = "ChudOS Lobby Viewer";
    private static bool shareMenu, shareHands, visible;
    private static Rect window = new(140f, 120f, 360f, 260f);
    private static readonly List<string> OpenMenus = new();
    private readonly List<int> recipients = new();
    private readonly List<int> expired = new();
    private readonly Dictionary<int, HandPair> guides = new();
    private PhotonRoom? room;
    private Material? material;
    private bool sentOpen, sentHands;
    private float nextTick, nextViewer;

    private sealed class HandPair(GameObject left, GameObject right)
    {
        internal readonly GameObject Left = left, Right = right;
        internal float LastUpdate, Expires;
    }

    [MenuButton("Share Menu Open Status", ButtonType.Toggle, Category = "Settings", Order = 865, runOption = RunOption.Once, Description = "Share when your ChudOS menu is open with viewers in this Photon lobby")]
    public static void EnableMenu() => shareMenu = true;
    [MenuDisable("Share Menu Open Status")]
    public static void DisableMenu() { shareMenu = false; visible = false; }

    [MenuButton("Share Ghost Hand Guides", ButtonType.Toggle, Category = "Settings", Order = 866, runOption = RunOption.Once, Description = "Exchange live ghost hand positions with other players who enable this setting")]
    public static void EnableHands() => shareHands = true;
    [MenuDisable("Share Ghost Hand Guides")]
    public static void DisableHands() => shareHands = false;

    [MenuButton("ChudOS Lobby Viewer", ButtonType.Press, Category = "Room", Order = 867, Notify = false)]
    public static void ToggleViewer()
    {
        if (!shareMenu)
        {
            NotifyLib.SendNotificationALL("Enable Share Menu Open Status in Settings to use the viewer.", 3500);
            return;
        }
        visible = !visible;
    }

    private void Awake()
    {
        PhotonNetwork.NetworkingClient.EventReceived += ReceiveHands;
        GUIManager.Register(WindowName, value => visible = shareMenu && value, () => visible, DrawViewer, () => window);
    }

    private static void DrawViewer() => window = MenuHelper.MakeWindow(847216, window, ViewerContents, WindowName);

    private static void ViewerContents(int id)
    {
        if (OpenMenus.Count == 0) MenuHelper.Label("No other players are sharing an open menu.");
        foreach (string nickname in OpenMenus) GUILayout.Label(nickname);
        if (MenuHelper.Button("Close")) visible = false;
        GUI.DragWindow();
    }

    private void Update()
    {
        if (!shareMenu && !shareHands && !sentOpen && !sentHands && guides.Count == 0 && room == null) return;
        float now = Time.unscaledTime;
        if (now < nextTick) return;
        nextTick = now + 0.1f;

        PhotonRoom? current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(room, current))
        {
            room = current;
            sentOpen = sentHands = false;
            ClearGuides();
            OpenMenus.Clear();
        }
        if (current == null) return;

        bool open = shareMenu && ChudOS.Core.Main.IsMenuOpen;
        if ((open != sentOpen || shareHands != sentHands) &&
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [OpenKey] = open, [HandsKey] = shareHands }))
        {
            sentOpen = open;
            sentHands = shareHands;
        }

        if (visible && now >= nextViewer)
        {
            nextViewer = now + 0.25f;
            OpenMenus.Clear();
            foreach (var peer in current.Players.Values)
                if (!peer.IsLocal && peer.CustomProperties.TryGetValue(OpenKey, out var value) && value is true)
                    OpenMenus.Add(peer.NickName);
        }

        if (!shareHands)
        {
            if (guides.Count != 0) ClearGuides();
        }
        else
        {
            expired.Clear();
            foreach (var pair in guides)
                if (now >= pair.Value.Expires || !current.Players.ContainsKey(pair.Key)) expired.Add(pair.Key);
            foreach (int actor in expired)
            {
                var pair = guides[actor];
                Destroy(pair.Left);
                Destroy(pair.Right);
                guides.Remove(actor);
            }
            if (GhostHands.TryGetPositions(out var left, out var right) && ValidPosition(left) && ValidPosition(right))
            {
                recipients.Clear();
                foreach (var peer in current.Players.Values)
                    if (!peer.IsLocal && SharesHands(peer)) recipients.Add(peer.ActorNumber);
                if (recipients.Count > 0)
                    PhotonNetwork.RaiseEvent(HandsEvent, new object[] { HandsKey, left, right },
                        new RaiseEventOptions { TargetActors = recipients.ToArray() }, SendOptions.SendUnreliable);
            }
        }

        if (!shareMenu && !shareHands && !sentOpen && !sentHands) room = null;
    }

    private static bool SharesHands(Photon.Realtime.Player player) =>
        player.CustomProperties.TryGetValue(HandsKey, out var value) && value is true;

    private void ReceiveHands(EventData data)
    {
        if (!shareHands || data.Code != HandsEvent || room == null || !ReferenceEquals(room, PhotonNetwork.CurrentRoom) ||
            !room.Players.TryGetValue(data.Sender, out var peer) || peer.IsLocal || !SharesHands(peer)) return;
        if (data.CustomData is not object[] values || values.Length != 3 || values[0] is not string key || key != HandsKey ||
            values[1] is not Vector3 left || values[2] is not Vector3 right || !ValidPosition(left) || !ValidPosition(right)) return;

        float now = Time.unscaledTime;
        if (!guides.TryGetValue(data.Sender, out var pair))
        {
            var shader = Shader.Find("Unlit/Color");
            if (shader == null || guides.Count >= 16) return;
            material ??= new Material(shader) { color = new Color(0.4f, 0.8f, 1f) };
            pair = new HandPair(CreateGuide(), CreateGuide());
            guides.Add(data.Sender, pair);
        }
        else if (now - pair.LastUpdate < 0.05f) return;
        pair.Left.transform.position = left;
        pair.Right.transform.position = right;
        pair.LastUpdate = now;
        pair.Expires = now + 0.65f;
    }

    private GameObject CreateGuide()
    {
        var guide = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        guide.name = "ChudOS Shared Ghost Hand";
        guide.transform.SetParent(transform);
        guide.transform.localScale = Vector3.one * 0.045f;
        var collider = guide.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        guide.GetComponent<Renderer>().sharedMaterial = material;
        return guide;
    }

    private static bool ValidPosition(Vector3 position) => position.sqrMagnitude < 100000000f;

    private void ClearGuides()
    {
        foreach (var pair in guides.Values) { Destroy(pair.Left); Destroy(pair.Right); }
        guides.Clear();
    }

    private void OnDestroy()
    {
        PhotonNetwork.NetworkingClient.EventReceived -= ReceiveHands;
        if (ReferenceEquals(room, PhotonNetwork.CurrentRoom) && PhotonNetwork.InRoom && (sentOpen || sentHands))
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [OpenKey] = false, [HandsKey] = false });
        GUIManager.Unregister(WindowName);
        visible = false;
        OpenMenus.Clear();
        ClearGuides();
        if (material != null) Destroy(material);
    }
}
