// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using ExitGames.Client.Photon;
using Photon.Pun;
using Photon.Realtime;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;

namespace ChudOS.Mods.Spammers;

internal sealed class SharedProjectiles : MonoBehaviour
{
    internal const string Key = "chudos.projectiles.v1";
    private const byte EventCode = 174;
    private static SharedProjectiles? instance;
    private static int mode;
    private static bool sharing;
    private int sequence;
    private float nextShot, nextPublish;
    private object? room;
    private readonly List<Preview> previews = new();
    private readonly Dictionary<int, (int Sequence, float Next)> received = new();
    private readonly List<int> targets = new();
    private sealed class Preview(SlingshotProjectile item, int token, float expires, int actor)
    {
        internal readonly SlingshotProjectile Item = item;
        internal readonly int Token = token;
        internal readonly float Expires = expires;
        internal readonly int Actor = actor;
    }
    internal static string Status { get; private set; } = "Native projectile mode.";
    [MenuButton("Projectile Visibility", ButtonType.Option, Category = "Settings", Order = 331, Options = new[] { "Native", "Local preview", "ChudOS peers" }, Notify = false)]
    public static void SetMode() => mode = ButtonManager.GetButton("Projectile Visibility")!.OptionIndex;
    [MenuButton("Share Custom Projectiles", ButtonType.Toggle, Category = "Settings", Order = 871, runOption = RunOption.Once, Description = "Opt in to cosmetic projectile replicas with compatible ChudOS peers. Replicas cause no networked hits.")]
    public static void EnableSharing() { sharing = true; CompanionState.Set(8, true); if (instance != null) instance.nextPublish = 0f; }
    [MenuDisable("Share Custom Projectiles")]
    public static void DisableSharing() { sharing = false; CompanionState.Set(8, false); if (instance != null) { instance.nextPublish = 0f; instance.Clear(); } }
    private void OnEnable() { instance = this; PhotonNetwork.NetworkingClient.EventReceived += Receive; }
    private void Update()
    {
        ProjectileCatalog.Tick();
        var current = PhotonNetwork.CurrentRoom;
        if (!ReferenceEquals(room, current)) { Clear(); room = current; sequence = 0; nextPublish = nextShot = 0; }
        if (PhotonNetwork.InRoom && Time.unscaledTime >= nextPublish)
        {
            nextPublish = Time.unscaledTime + 5f;
            if ((sharing || PhotonNetwork.LocalPlayer.CustomProperties.ContainsKey(Key)) &&
                (!PhotonNetwork.LocalPlayer.CustomProperties.TryGetValue(Key, out var value) || !Equals(value, sharing)))
                PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = sharing });
        }
        for (int i = previews.Count - 1; i >= 0; i--)
        {
            var p = previews[i];
            bool peerEnabled = p.Actor == 0 || !ChudOS.Mods.Preview.PreviewLimits.Blocked(p.Actor) && PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom.Players.TryGetValue(p.Actor, out var peer) && peer.CustomProperties.TryGetValue(Key, out var enabled) && enabled is true;
            if (peerEnabled && p.Item != null && p.Item.gameObject.activeSelf && p.Item.myProjectileCount == p.Token && Time.unscaledTime < p.Expires) continue;
            Return(p); previews.RemoveAt(i);
        }
        if (received.Count > 0)
            foreach (int actor in received.Keys.Where(actor => !PhotonNetwork.InRoom || !PhotonNetwork.CurrentRoom.Players.ContainsKey(actor)).ToArray()) received.Remove(actor);
    }
    internal static bool Launch(Vector3 position, Vector3 velocity)
    {
        if (instance == null || !CreativeTools.Finite(position) || !CreativeTools.Finite(velocity)) return false;
        var entry = ProjectileCatalog.Selected;
        if (mode == 0)
        {
            bool result = ProjectileCatalog.Release(entry, ThrowableSpam.LeftHand, velocity);
            Status = ProjectileCatalog.Status; return result;
        }
        return instance.PreviewLaunch(entry, position, velocity, mode == 2);
    }
    private bool PreviewLaunch(ProjectileCatalog.Entry? entry, Vector3 position, Vector3 velocity, bool send)
    {
        if (Time.unscaledTime < nextShot) return false;
        nextShot = Time.unscaledTime + .25f;
        if (send && !sharing) { Status = "Enable Share Custom Projectiles on both clients."; return false; }
        if (!Create(entry, position, velocity)) { Status = ProjectileCatalog.Status; return false; }
        Status = "Local projectile preview.";
        if (!send || !PhotonNetwork.InRoom) return true;
        targets.Clear();
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
            if (!peer.IsLocal && peer.CustomProperties.TryGetValue(Key, out var value) && value is true) targets.Add(peer.ActorNumber);
        if (targets.Count == 0) { Status = "Local preview: no opted-in projectile peers."; return true; }
        bool queued = PhotonNetwork.RaiseEvent(EventCode, new object[] { Key, ++sequence, entry!.Id, position, Vector3.ClampMagnitude(velocity, 30f) },
            new RaiseEventOptions { TargetActors = targets.ToArray() }, SendOptions.SendUnreliable);
        Status = queued ? "Projectile replica queued for " + targets.Count + " ChudOS peers." : "The projectile send was not queued.";
        return queued;
    }
    private bool Create(ProjectileCatalog.Entry? entry, Vector3 position, Vector3 velocity, int actor = 0)
    {
        if (previews.Count >= 64 || actor != 0 && previews.Count(p => p.Actor == actor) >= 8 || ObjectPools.instance == null) return false;
        var source = ProjectileCatalog.Resolve(entry, false) ?? ProjectileCatalog.Resolve(entry, true);
        if (source?.projectilePrefab == null) return false;
        var obj = ObjectPools.instance.Instantiate(source.projectilePrefab, true);
        if (obj == null) return false;
        var item = obj.GetComponent<SlingshotProjectile>();
        if (item == null) { ObjectPools.instance.Destroy(obj); return false; }
        try { item.Launch(position, Vector3.ClampMagnitude(velocity, 30f), null!, false, false, ++sequence, 1f, true, CreativeTools.Theme); }
        catch (Exception ex)
        {
            if (obj != null && ObjectPools.instance != null) ObjectPools.instance.Destroy(obj);
            Status = "Projectile preview unavailable: " + ex.GetType().Name;
            return false;
        }
        previews.Add(new Preview(item, item.myProjectileCount, Time.unscaledTime + 8f, actor));
        return true;
    }
    private void Receive(EventData data)
    {
        if (!sharing || ChudOS.Mods.Preview.PreviewLimits.Blocked(data.Sender) || data.Code != EventCode || !PhotonNetwork.InRoom || !ReferenceEquals(room, PhotonNetwork.CurrentRoom) ||
            !PhotonNetwork.CurrentRoom.Players.TryGetValue(data.Sender, out var peer) || peer.IsLocal ||
            !peer.CustomProperties.TryGetValue(Key, out var enabled) || enabled is not true) return;
        if (data.CustomData is not object[] v || v.Length != 5 || v[0] is not string key || key != Key || v[1] is not int seq || seq <= 0 ||
            v[2] is not string id || id.Length > 180 || v[3] is not Vector3 position || v[4] is not Vector3 velocity ||
            !CreativeTools.Finite(position) || !CreativeTools.Finite(velocity) || position.sqrMagnitude > 100000000f || velocity.sqrMagnitude > 901f) return;
        if (received.TryGetValue(data.Sender, out var previous) && (seq <= previous.Sequence || Time.unscaledTime < previous.Next)) return;
        if (received.Count >= 64 && !received.ContainsKey(data.Sender)) return;
        received[data.Sender] = (seq, Time.unscaledTime + .2f);
        Create(ProjectileCatalog.Entries.FirstOrDefault(e => e.Id == id), position, velocity, data.Sender);
    }
    private static void Return(Preview p)
    {
        if (p.Item != null && p.Item.gameObject.activeSelf && p.Item.myProjectileCount == p.Token && p.Item.projectileOwner == null && ObjectPools.instance != null)
            ObjectPools.instance.Destroy(p.Item.gameObject);
    }
    private void Clear() { foreach (var p in previews) Return(p); previews.Clear(); received.Clear(); }
    private void OnDisable()
    {
        ProjectileCatalog.CancelPending();
        PhotonNetwork.NetworkingClient.EventReceived -= Receive;
        if (PhotonNetwork.InRoom && PhotonNetwork.LocalPlayer != null && ReferenceEquals(room, PhotonNetwork.CurrentRoom)) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = false });
        Clear(); if (instance == this) instance = null;
    }
}
