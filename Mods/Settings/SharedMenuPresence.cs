// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries.Notifications;
using ChudOS.Libraries;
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
    private readonly List<int> legacyRecipients = new();
    private readonly List<int> expired = new();
    private readonly Dictionary<int, HandPair> guides = new();
    private PhotonRoom? room;
    private Material? material;
    private bool sentOpen, sentHands, published;
    private int sequence;
    private readonly Dictionary<int, int> sequences = new();
    private float nextTick, nextViewer;
    internal static bool MenuSharing => shareMenu;

    private sealed class HandPair(GameObject left, GameObject right)
    {
        internal readonly GameObject Left = left, Right = right;
        internal float LastUpdate, Expires;
        internal Vector3 TargetLeft, TargetRight;
    }

    [MenuButton("Share Menu Open Status", ButtonType.Toggle, Category = "Settings", Order = 865, runOption = RunOption.Once, Description = "Share when your ChudOS menu is open with viewers in this Photon lobby")]
    public static void EnableMenu() { shareMenu = true; CompanionState.Set(1, true); }
    [MenuDisable("Share Menu Open Status")]
    public static void DisableMenu() { shareMenu = false; visible = false; CompanionState.Set(1, false); }

    [MenuButton("Share Ghost Hand Guides", ButtonType.Toggle, Category = "Settings", Order = 866, runOption = RunOption.Once, Description = "Exchange live ghost hand positions with other players who enable this setting")]
    public static void EnableHands() { shareHands = true; CompanionState.Set(2, true); }
    [MenuDisable("Share Ghost Hand Guides")]
    public static void DisableHands() { shareHands = false; CompanionState.Set(2, false); }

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
        CompanionState.Tick();
        if (!shareMenu && !shareHands && !sentOpen && !sentHands && guides.Count == 0 && room == null) return;
        float now = Time.unscaledTime;
        if (now < nextTick) return;
        nextTick = now + 0.1f;

        PhotonRoom? current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(room, current))
        {
            room = current;
            sentOpen = sentHands = published = false;
            sequences.Clear(); sequence = 0;
            ClearGuides();
            OpenMenus.Clear();
        }
        if (current == null) return;

        bool open = shareMenu && ChudOS.Core.Main.IsMenuOpen;
        var properties = PhotonNetwork.LocalPlayer.CustomProperties;
        if ((!published || open != sentOpen || shareHands != sentHands ||
             !properties.TryGetValue(OpenKey, out var actualOpen) || !Equals(actualOpen, open) ||
             !properties.TryGetValue(HandsKey, out var actualHands) || !Equals(actualHands, shareHands)) &&
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [OpenKey] = open, [HandsKey] = shareHands }))
        {
            sentOpen = open;
            sentHands = shareHands;
            published = true;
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
                if (ChudOS.Mods.Preview.PreviewLimits.Blocked(pair.Key) || now >= pair.Value.Expires || !current.Players.TryGetValue(pair.Key, out var peer) || !SharesHands(peer)) expired.Add(pair.Key);
            foreach (int actor in expired)
            {
                var pair = guides[actor];
                Destroy(pair.Left);
                Destroy(pair.Right);
                guides.Remove(actor);
            }
            foreach (int actor in sequences.Keys.Where(actor => !current.Players.ContainsKey(actor)).ToArray()) sequences.Remove(actor);
            if (GhostHands.TryGetNetworkPositions(out var left, out var right) && ValidPosition(left) && ValidPosition(right))
            {
                recipients.Clear();
                legacyRecipients.Clear();
                foreach (var peer in current.Players.Values)
                    if (!peer.IsLocal && SharesHands(peer))
                    {
                        if (peer.CustomProperties.TryGetValue(CompanionState.Key, out var version) && version is string s && s.StartsWith("2|", StringComparison.Ordinal)) recipients.Add(peer.ActorNumber);
                        else legacyRecipients.Add(peer.ActorNumber);
                    }
                if (recipients.Count > 0)
                    PhotonNetwork.RaiseEvent(HandsEvent, new object[] { HandsKey, left, right, ++sequence },
                        new RaiseEventOptions { TargetActors = recipients.ToArray() }, SendOptions.SendUnreliable);
                if (legacyRecipients.Count > 0)
                    PhotonNetwork.RaiseEvent(HandsEvent, new object[] { HandsKey, left, right },
                        new RaiseEventOptions { TargetActors = legacyRecipients.ToArray() }, SendOptions.SendUnreliable);
            }
        }

        if (!shareMenu && !shareHands && !sentOpen && !sentHands) room = null;
    }

    private static bool SharesHands(Photon.Realtime.Player player) =>
        player.CustomProperties.TryGetValue(HandsKey, out var value) && value is true;

    private void ReceiveHands(EventData data)
    {
        if (!shareHands || ChudOS.Mods.Preview.PreviewLimits.Blocked(data.Sender) || data.Code != HandsEvent || room == null || !ReferenceEquals(room, PhotonNetwork.CurrentRoom) ||
            !room.Players.TryGetValue(data.Sender, out var peer) || peer.IsLocal || !SharesHands(peer)) return;
        if (data.CustomData is not object[] values || values.Length is not (3 or 4) || values[0] is not string key || key != HandsKey ||
            values[1] is not Vector3 left || values[2] is not Vector3 right || !ValidPosition(left) || !ValidPosition(right)) return;
        if (values.Length == 4)
        {
            if (values[3] is not int seq || sequences.TryGetValue(data.Sender, out int previous) && !CompanionState.Newer(seq, previous)) return;
            sequences[data.Sender] = seq;
        }

        float now = Time.unscaledTime;
        if (!guides.TryGetValue(data.Sender, out var pair))
        {
            var shader = Shader.Find("Unlit/Color") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            if (shader == null || guides.Count >= Mathf.Min(64, room.MaxPlayers > 0 ? room.MaxPlayers : 64)) return;
            material ??= new Material(shader) { color = new Color(0.4f, 0.8f, 1f) };
            pair = new HandPair(CreateGuide(), CreateGuide());
            guides.Add(data.Sender, pair);
            pair.Left.transform.position = left; pair.Right.transform.position = right;
        }
        else if (now - pair.LastUpdate < 0.05f) return;
        pair.TargetLeft = left;
        pair.TargetRight = right;
        pair.LastUpdate = now;
        pair.Expires = now + 1.2f;
    }

    private void LateUpdate()
    {
        float blend = 1f - Mathf.Exp(-20f * Time.unscaledDeltaTime);
        foreach (var pair in guides.Values)
        {
            pair.Left.transform.position = Vector3.Lerp(pair.Left.transform.position, pair.TargetLeft, blend);
            pair.Right.transform.position = Vector3.Lerp(pair.Right.transform.position, pair.TargetRight, blend);
        }
    }

    private GameObject CreateGuide()
    {
        var guide = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        guide.name = "ChudOS Shared Ghost Hand";
        guide.layer = 2;
        guide.transform.SetParent(transform);
        guide.transform.localScale = Vector3.one * 0.045f;
        var collider = guide.GetComponent<Collider>();
        collider.enabled = false;
        Destroy(collider);
        guide.GetComponent<Renderer>().sharedMaterial = material;
        return guide;
    }

    private static bool ValidPosition(Vector3 position) => CompanionState.Valid(position);

    private void ClearGuides()
    {
        foreach (var pair in guides.Values) { Destroy(pair.Left); Destroy(pair.Right); }
        guides.Clear();
        sequences.Clear();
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
