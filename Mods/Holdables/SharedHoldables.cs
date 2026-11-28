// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Core.Managers;
using ChudOS.Mods.Settings;
using ChudOS.Stuff;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace ChudOS.Mods.Holdables;

internal sealed class SharedHoldables : MonoBehaviour
{
    private const string EnabledKey = "chudos.holdables.enabled.v1", StateKey = "chudos.holdables.state.v1";
    private static readonly LocalSlot?[] Local = new LocalSlot?[2];
    private static readonly Dictionary<string, GameObject> Custom = new(StringComparer.Ordinal);
    private static bool sharing;
    private static int revision, customRevision;
    private static MaterialPropertyBlock? captureProperties;
    private readonly BuiltinHoldables builtin = new();
    private readonly Dictionary<int, RemotePlayer> peers = new();
    private readonly List<int> stale = new();
    private Photon.Realtime.Room? room;
    private int lastRevision = -1, lastAppearance = -1;
    private string published = "";
    private bool advertised, publishKnown;
    private float nextScan;
    private Material? replicaMaterial;

    private sealed class LocalSlot(object owner, string id, GameObject model, Vector3 scale, bool visual = false)
    {
        internal readonly object Owner = owner;
        internal readonly string Id = id;
        internal readonly GameObject Model = model;
        internal readonly Vector3 Scale = scale;
        internal readonly bool Visual = visual;
    }
    internal sealed class Wire
    {
        public string Id = "";
        public float[] Pose = Array.Empty<float>();
        public bool Original;
        public int Tint;
        public Part[]? Parts;
    }
    internal sealed class Part
    {
        public int Shape;
        public float[] Pose = Array.Empty<float>();
        public int Tint;
    }
    private sealed class RemotePlayer
    {
        internal string Json = "";
        internal int CustomRevision = -1;
        internal readonly RemoteSlot?[] Slots = new RemoteSlot?[2];
    }
    private sealed class RemoteSlot(GameObject model, Wire state)
    {
        internal readonly GameObject Model = model;
        internal Wire State = state;
        internal Transform[] Pieces = Array.Empty<Transform>();
    }

    [MenuButton("Networked Holdables", ButtonType.Toggle, Category = "Settings", Order = 870, runOption = RunOption.Once, Description = "Opt in to share premade models and bounded visual replicas of holdable tools. Custom bundles must be loaded locally. Camera feeds and audio are not streamed.")]
    public static void EnableSharing() { sharing = true; revision++; }
    [MenuDisable("Networked Holdables")]
    public static void DisableSharing() { sharing = false; revision++; }

    private static readonly HashSet<string> VisualModes = new(StringComparer.Ordinal)
    {
        "Magic 8-Ball", "Dice Pair", "Glow Sticks", "Kite", "Fidget Spinner", "Slinky", "Lava Lamp", "Newtons Cradle", "Hourglass", "Pinwheel",
        "Handheld Camera", "Squeeze Toy", "Custom Flashlight", "Measuring Tape", "Dual Hand Orbs"
    };
    internal static void EquipVisual(object owner, int hand, string mode, GameObject model)
    {
        if (!VisualModes.Contains(mode)) return;
        Local[hand] = new LocalSlot(owner, "visual:" + mode, model, Vector3.one, true); revision++;
    }
    internal static void RegisterCustom(string id, GameObject prefab)
    {
        string key = "custom:" + id;
        if (Custom.TryGetValue(key, out var previous) && previous == prefab) return;
        Custom[key] = prefab; customRevision++;
    }
    internal static void Equip(object owner, int hand, string id, GameObject model, Vector3 scale)
    {
        if (hand < 0 || hand > 1 || string.IsNullOrEmpty(id)) return;
        // A moving single-hand feature transfers its existing slot instead of duplicating it.
        for (int i = 0; i < 2; i++)
            if (i != hand && Local[i] is { } other && ReferenceEquals(other.Owner, owner) && other.Model == model) { Local[i] = null; revision++; }
        var previous = Local[hand];
        if (previous != null && ReferenceEquals(previous.Owner, owner) && previous.Model == model && previous.Id == id) return;
        Local[hand] = new LocalSlot(owner, id, model, scale); revision++;
    }
    internal static void Remove(object owner, int hand)
    {
        if (Local[hand] is { } slot && ReferenceEquals(slot.Owner, owner)) { Local[hand] = null; revision++; }
    }
    internal static void RemoveOwner(object owner) { Remove(owner, 0); Remove(owner, 1); }

    private void Update()
    {
        if (Time.unscaledTime < nextScan) return;
        nextScan = Time.unscaledTime + 0.25f;
        var current = PhotonNetwork.InRoom ? PhotonNetwork.CurrentRoom : null;
        if (!ReferenceEquals(room, current))
        {
            ClearPeers(); room = current; advertised = false; publishKnown = false; published = "";
            lastRevision = lastAppearance = -1;
        }
        for (int i = 0; i < 2; i++)
            if (Local[i] is { } slot && slot.Model == null) { Local[i] = null; revision++; }
        if (current == null) return;
        bool changed = lastRevision != revision || lastAppearance != ExpansionPreferences.Revision || sharing && Local.Any(s => s?.Visual == true);
        if (changed || advertised != sharing || !publishKnown)
        {
            string json = sharing ? Encode() : "";
            if (!RequiresPublish(sharing, publishKnown, json == published && advertised == sharing, PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(EnabledKey), PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(StateKey)) || PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [EnabledKey] = sharing, [StateKey] = json }))
            {
                publishKnown = true; published = json; advertised = sharing; lastRevision = revision; lastAppearance = ExpansionPreferences.Revision;
            }
        }
        if (!sharing) { ClearPeers(); return; }
        foreach (string key in Custom.Where(p => p.Value == null).Select(p => p.Key).ToArray()) { Custom.Remove(key); customRevision++; }
        stale.Clear();
        foreach (var pair in peers)
            if (!current.Players.TryGetValue(pair.Key, out var player) || !Shares(player)) stale.Add(pair.Key);
        foreach (int actor in stale) { ClearPeer(peers[actor]); peers.Remove(actor); }
        foreach (var player in current.Players.Values)
        {
            if (player.IsLocal || !Shares(player)) continue;
            if (!peers.TryGetValue(player.ActorNumber, out var peer))
            {
                if (peers.Count >= 16) continue;
                peers[player.ActorNumber] = peer = new RemotePlayer();
            }
            string json = player.CustomProperties[StateKey] as string ?? "";
            if (json == peer.Json && peer.CustomRevision == customRevision) continue;
            peer.Json = json; peer.CustomRevision = customRevision;
            var states = Decode(json);
            if (states == null) { ClearPeer(peer); continue; }
            for (int hand = 0; hand < 2; hand++)
            {
                var state = states[hand];
                if (state == null) { if (peer.Slots[hand]?.Model != null) Destroy(peer.Slots[hand]!.Model); peer.Slots[hand] = null; continue; }
                if (state.Parts != null)
                {
                    ApplyVisual(peer, hand, state);
                    continue;
                }
                if (peer.Slots[hand]?.Model != null) Destroy(peer.Slots[hand]!.Model);
                peer.Slots[hand] = null;
                GameObject? prefab = null;
                if (BuiltinHoldables.Contains(state.Id)) prefab = builtin.Get(state.Id, transform);
                else Custom.TryGetValue(state.Id, out prefab);
                if (prefab == null) continue;
                var model = Instantiate(prefab, transform); model.name = "ChudOS Shared Holdable"; model.SetActive(true);
                foreach (var collider in model.GetComponentsInChildren<Collider>(true)) collider.enabled = false;
                foreach (var body in model.GetComponentsInChildren<Rigidbody>(true)) { body.isKinematic = true; body.useGravity = false; }
                foreach (var audio in model.GetComponentsInChildren<AudioSource>(true)) audio.enabled = false;
                foreach (Transform child in model.GetComponentsInChildren<Transform>(true)) child.gameObject.layer = 2;
                if (!state.Original)
                {
                    Color32 color = new((byte)(state.Tint >> 24), (byte)(state.Tint >> 16), (byte)(state.Tint >> 8), (byte)state.Tint);
                    foreach (var renderer in model.GetComponentsInChildren<Renderer>(true)) ChudOS.Libraries.CreativeTools.Paint(renderer, color);
                }
                peer.Slots[hand] = new RemoteSlot(model, state);
            }
        }
    }
    internal static bool RequiresPublish(bool enabled, bool known, bool unchanged, bool hasEnabledKey, bool hasStateKey) =>
        !(known && unchanged) && (enabled || hasEnabledKey || hasStateKey);
    private static bool Shares(Photon.Realtime.Player player) => player.CustomProperties.TryGetValue(EnabledKey, out var value) && value is true;
    private static string Encode()
    {
        var states = new Wire?[2];
        Color32 color = ExpansionPreferences.HoldableColor;
        int packed = color.r << 24 | color.g << 16 | color.b << 8 | color.a;
        var offset = ExpansionPreferences.HoldableOffset;
        var rotation = ExpansionPreferences.HoldableRotation;
        for (int hand = 0; hand < 2; hand++)
        {
            var slot = Local[hand]; if (slot == null || slot.Model == null) continue;
            if (slot.Visual)
            {
                states[hand] = CaptureVisual(slot, hand);
                continue;
            }
            var scale = slot.Scale * ExpansionPreferences.HoldableSize;
            states[hand] = new Wire { Id = slot.Id, Original = ExpansionPreferences.OriginalHoldableColors, Tint = packed,
                Pose = new[] { offset.x, offset.y, offset.z, rotation.x, rotation.y, rotation.z, scale.x, scale.y, scale.z } };
        }
        return JsonConvert.SerializeObject(states);
    }
    internal static Wire?[]? Decode(string json)
    {
        if (json.Length == 0 || json.Length > 16384) return null;
        try
        {
            var states = JsonConvert.DeserializeObject<Wire?[]>(json, new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None });
            if (states == null || states.Length != 2) return null;
            foreach (var state in states)
            {
                if (state == null) continue;
                if (state.Id == null || state.Id.Length > 180 || (!BuiltinHoldables.Contains(state.Id) && !state.Id.StartsWith("custom:", StringComparison.Ordinal) && !state.Id.StartsWith("visual:", StringComparison.Ordinal)) || state.Pose == null || state.Pose.Length != 9) return null;
                if (state.Id.StartsWith("visual:", StringComparison.Ordinal))
                {
                    if (!VisualModes.Contains(state.Id.Substring(7)) || state.Parts == null || state.Parts.Length > 24) return null;
                    foreach (var part in state.Parts)
                    {
                        if (part == null || part.Shape < 0 || part.Shape > 6 || part.Pose == null || part.Pose.Length != 9) return null;
                        for (int i = 0; i < 9; i++)
                        {
                            float value = part.Pose[i];
                            if (float.IsNaN(value) || float.IsInfinity(value) || Mathf.Abs(value) > (i < 3 ? 12f : i < 6 ? 720f : 4f) || i >= 6 && value <= 0) return null;
                        }
                    }
                }
                else if (state.Parts != null) return null;
                for (int i = 0; i < 9; i++)
                {
                    float value = state.Pose[i];
                    if (float.IsNaN(value) || float.IsInfinity(value) || Mathf.Abs(value) > (i < 3 ? 2f : i < 6 ? 720f : 4f) || i >= 6 && value <= 0f) return null;
                }
            }
            return states;
        }
        catch (JsonException) { return null; }
    }
    private static Wire CaptureVisual(LocalSlot slot, int hand)
    {
        Transform anchor = hand == 0 ? ChudOS.Libraries.CreativeTools.Left : ChudOS.Libraries.CreativeTools.Right;
        var parts = new List<Part>(24);
        foreach (var renderer in slot.Model.GetComponentsInChildren<MeshRenderer>())
        {
            if (!renderer.enabled || !renderer.gameObject.activeInHierarchy || parts.Count >= 24) continue;
            var mesh = renderer.GetComponent<MeshFilter>()?.sharedMesh; if (mesh == null) continue;
            int shape = mesh.name switch { "Sphere" => 0, "Capsule" => 1, "Cylinder" => 2, "Cube" => 3, "Plane" => 4, "Quad" => 5, "ChudOS Activity Star" => 6, _ => -1 };
            if (shape < 0) continue;
            Vector3 position = anchor.InverseTransformPoint(renderer.transform.position), rotation = (Quaternion.Inverse(anchor.rotation) * renderer.transform.rotation).eulerAngles, scale = renderer.transform.lossyScale;
            if (position.sqrMagnitude > 144f || scale.x <= 0 || scale.y <= 0 || scale.z <= 0 || scale.x > 4 || scale.y > 4 || scale.z > 4) continue;
            Color32 color = renderer.sharedMaterial != null && renderer.sharedMaterial.HasProperty("_Color") ? renderer.sharedMaterial.color : Color.white;
            if (renderer.HasPropertyBlock()) { captureProperties ??= new MaterialPropertyBlock(); renderer.GetPropertyBlock(captureProperties); color = captureProperties.GetColor("_Color"); }
            float Round(float value) => Mathf.Round(value * 1000f) * 0.001f;
            parts.Add(new Part { Shape = shape, Tint = color.r << 24 | color.g << 16 | color.b << 8 | color.a, Pose = new[] { Round(position.x), Round(position.y), Round(position.z), Round(rotation.x), Round(rotation.y), Round(rotation.z), Mathf.Max(0.001f, Round(scale.x)), Mathf.Max(0.001f, Round(scale.y)), Mathf.Max(0.001f, Round(scale.z)) } });
        }
        return new Wire { Id = slot.Id, Original = true, Pose = new[] { 0f, 0f, 0f, 0f, 0f, 0f, 1f, 1f, 1f }, Parts = parts.ToArray() };
    }
    private void ApplyVisual(RemotePlayer peer, int hand, Wire state)
    {
        var slot = peer.Slots[hand]; var parts = state.Parts!;
        if (slot == null || slot.State.Id != state.Id || slot.Pieces.Length != parts.Length)
        {
            if (slot?.Model != null) Destroy(slot.Model);
            var root = new GameObject("ChudOS Shared Visual Holdable"); root.transform.SetParent(transform, false);
            slot = new RemoteSlot(root, state) { Pieces = new Transform[parts.Length] }; peer.Slots[hand] = slot;
            replicaMaterial ??= new Material(Shader.Find("Unlit/Color") ?? Shader.Find("Sprites/Default"));
            for (int i = 0; i < parts.Length; i++)
            {
                var piece = GameObject.CreatePrimitive(parts[i].Shape == 6 ? PrimitiveType.Cube : (PrimitiveType)parts[i].Shape); piece.layer = 2; piece.transform.SetParent(root.transform, false);
                var collider = piece.GetComponent<Collider>(); collider.enabled = false; Destroy(collider);
                if (parts[i].Shape == 6) piece.GetComponent<MeshFilter>().sharedMesh = ChudOS.Mods.Expansion.Beta4ActivityBridge.Star;
                var renderer = piece.GetComponent<Renderer>(); renderer.sharedMaterial = replicaMaterial; renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; renderer.receiveShadows = false;
                slot.Pieces[i] = piece.transform;
            }
        }
        slot.State = state;
        for (int i = 0; i < parts.Length; i++)
        {
            var part = parts[i]; var point = part.Pose; var piece = slot.Pieces[i];
            piece.localPosition = new Vector3(point[0], point[1], point[2]); piece.localRotation = Quaternion.Euler(point[3], point[4], point[5]); piece.localScale = new Vector3(point[6], point[7], point[8]);
            ChudOS.Libraries.CreativeTools.Paint(piece.GetComponent<Renderer>(), new Color32((byte)(part.Tint >> 24), (byte)(part.Tint >> 16), (byte)(part.Tint >> 8), (byte)part.Tint));
        }
    }
    private void LateUpdate()
    {
        if (!sharing || peers.Count == 0) return;
        foreach (var pair in peers)
        {
            VRRig? owner = null;
            foreach (var candidate in VRRigCache.ActiveRigs)
                if (candidate != null && !candidate.isLocal && candidate.Creator?.ActorNumber == pair.Key) { owner = candidate; break; }
            for (int hand = 0; hand < 2; hand++)
            {
                var slot = pair.Value.Slots[hand]; if (slot?.Model == null) continue;
                bool visible = owner != null && owner.gameObject.activeInHierarchy;
                if (slot.Model.activeSelf != visible) slot.Model.SetActive(visible);
                if (!visible) continue;
                Transform anchor = hand == 0 ? owner!.leftHandTransform : owner!.rightHandTransform;
                if (anchor == null) continue;
                var p = slot.State.Pose;
                slot.Model.transform.SetPositionAndRotation(anchor.TransformPoint(new Vector3(p[0], p[1], p[2])), anchor.rotation * Quaternion.Euler(p[3], p[4], p[5]));
                slot.Model.transform.localScale = new Vector3(p[6], p[7], p[8]);
            }
        }
    }
    private static void ClearPeer(RemotePlayer peer)
    {
        for (int i = 0; i < 2; i++) { if (peer.Slots[i]?.Model != null) Destroy(peer.Slots[i]!.Model); peer.Slots[i] = null; }
    }
    private void ClearPeers() { foreach (var peer in peers.Values) ClearPeer(peer); peers.Clear(); }
    private void OnDestroy()
    {
        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null && advertised)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [EnabledKey] = false, [StateKey] = "" });
        ClearPeers(); builtin.Dispose(); Custom.Clear(); if (replicaMaterial != null) Destroy(replicaMaterial);
        Local[0] = Local[1] = null;
    }
}
