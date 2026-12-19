// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;
namespace ChudOS.Mods.Settings;

internal sealed class SharedMenuView : MonoBehaviour
{
    private const string Key = "chudos.menu.page.v1";
    private static bool visible;
    private readonly Dictionary<int, Replica> replicas = new();
    private readonly List<int> stale = new();
    private object? room;
    private float next;
    private string sent = "";
    private Material? material;
    internal sealed class Page
    {
        public string Category = "";
        public string[] Buttons = Array.Empty<string>();
        public int Enabled;
    }
    private sealed class Replica(GameObject root, TextMesh text)
    {
        internal readonly GameObject Root = root;
        internal readonly TextMesh Text = text;
        internal string Json = "";
        internal Transform? Anchor;
    }
    [MenuButton("Show Shared Menus", ButtonType.Toggle, Category = "Settings", Order = 872, runOption = RunOption.Once, Description = "Show read-only menu previews shared by other ChudOS users. Enable Share Menu Open Status to publish yours.")]
    public static void EnableView() => visible = true;
    [MenuDisable("Show Shared Menus")]
    public static void DisableView() => visible = false;
    private void Update()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + .5f;
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) { Clear(); room = PhotonNetwork.CurrentRoom; sent = ""; }
        if (!PhotonNetwork.InRoom) return;
        bool open = SharedMenuPresence.MenuSharing && ChudOS.Core.Main.IsMenuOpen;
        string json = "";
        if (open)
        {
            var buttons = CategoryManager.GetVisibleButtons().Take(8).ToArray();
            var page = new Page { Category = CompanionProtocol.Text(CategoryManager.CurrentCategory, 48), Buttons = buttons.Select(b => CompanionProtocol.Text(b.Name, 48)).ToArray() };
            for (int i = 0; i < buttons.Length; i++) if (buttons[i].Enabled) page.Enabled |= 1 << i;
            json = JsonConvert.SerializeObject(page);
        }
        var properties = PhotonNetwork.LocalPlayer.CustomProperties;
        if (json != sent || properties.ContainsKey(Key) && !Equals(properties[Key], json) || open && !properties.ContainsKey(Key))
            if (PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = json })) sent = json;
        stale.Clear();
        foreach (var pair in replicas)
            if (!visible || ChudOS.Mods.Preview.PreviewLimits.Blocked(pair.Key) || !PhotonNetwork.CurrentRoom.Players.TryGetValue(pair.Key, out var peer) || !peer.CustomProperties.TryGetValue(Key, out var state) || state is not string value || value.Length == 0) stale.Add(pair.Key);
        foreach (int actor in stale) { Destroy(replicas[actor].Root); replicas.Remove(actor); }
        if (!visible) return;
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (peer.IsLocal || ChudOS.Mods.Preview.PreviewLimits.Blocked(peer.ActorNumber) || !peer.CustomProperties.TryGetValue(Key, out var state) || state is not string value || value.Length == 0) continue;
            var page = Parse(value);
            if (page == null) { if (replicas.TryGetValue(peer.ActorNumber, out var invalid)) { Destroy(invalid.Root); replicas.Remove(peer.ActorNumber); } continue; }
            if (!replicas.TryGetValue(peer.ActorNumber, out var replica))
            {
                if (replicas.Count >= 64) continue;
                replica = Create(); replicas.Add(peer.ActorNumber, replica);
            }
            if (replica.Json != value)
            {
                replica.Json = value;
                replica.Text.text = "ChudOS / " + CompanionProtocol.Text(page.Category, 48) + "\n" +
                    string.Join("\n", page.Buttons.Select((name, i) => ((page.Enabled & 1 << i) != 0 ? "[ON] " : "") + CompanionProtocol.Text(name, 48)));
            }
            replica.Anchor = null;
            foreach (var rig in VRRigCache.ActiveRigs)
                if (rig != null && !rig.isLocal && rig.Creator?.ActorNumber == peer.ActorNumber) { replica.Anchor = rig.leftHandTransform; break; }
            replica.Root.SetActive(replica.Anchor != null);
        }
    }
    internal static Page? Parse(string json)
    {
        if (json.Length > 4096) return null;
        try
        {
            var page = JsonConvert.DeserializeObject<Page>(json, new JsonSerializerSettings { MaxDepth = 4, TypeNameHandling = TypeNameHandling.None });
            return page != null && CompanionProtocol.Page(page.Category, page.Buttons, page.Enabled) ? page : null;
        }
        catch (JsonException) { return null; }
    }
    private Replica Create()
    {
        var root = GameObject.CreatePrimitive(PrimitiveType.Cube); root.name = "ChudOS Shared Menu"; root.layer = 2;
        root.transform.SetParent(transform, false); root.transform.localScale = new Vector3(.22f, .3f, .008f);
        var collider = root.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
        material ??= new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default")) { color = new Color(.04f, .07f, .07f) };
        root.GetComponent<Renderer>().sharedMaterial = material;
        var label = new GameObject("ChudOS Shared Menu Text"); label.layer = 2; label.transform.SetParent(root.transform, false);
        label.transform.localPosition = new Vector3(-.45f, .45f, -.6f); label.transform.localScale = new Vector3(1f / .22f, 1f / .3f, 1f / .008f);
        var text = label.AddComponent<TextMesh>(); text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 36; text.characterSize = .004f; text.anchor = TextAnchor.UpperLeft; text.richText = false; text.color = Color.white;
        label.GetComponent<Renderer>().sharedMaterial = text.font.material;
        return new Replica(root, text);
    }
    private void LateUpdate()
    {
        foreach (var replica in replicas.Values)
            if (replica.Anchor != null) replica.Root.transform.SetPositionAndRotation(replica.Anchor.TransformPoint(new Vector3(0, .14f, .08f)), replica.Anchor.rotation * Quaternion.Euler(90, 0, 0));
    }
    private void Clear() { foreach (var replica in replicas.Values) Destroy(replica.Root); replicas.Clear(); }
    private void OnDestroy()
    {
        if (PhotonNetwork.InRoom && ReferenceEquals(room, PhotonNetwork.CurrentRoom) && PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(Key)) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = "" });
        Clear(); if (material != null) Destroy(material);
    }
}
