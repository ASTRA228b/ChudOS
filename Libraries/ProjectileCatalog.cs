// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using ChudOS.Stuff;
using GorillaNetworking;
using HarmonyLib;
using UnityEngine;

namespace ChudOS.Libraries;

internal static class ProjectileCatalog
{
    internal sealed class Entry(string id, string name, int index)
    {
        internal readonly string Id = id, Name = name;
        internal readonly int Index = index;
    }
    private static readonly List<Entry> entries = new();
    private static readonly Dictionary<string, float> loads = new(StringComparer.Ordinal);
    private static readonly AccessTools.FieldRef<GorillaVelocityEstimator, Vector3> Velocity = AccessTools.FieldRefAccess<GorillaVelocityEstimator, Vector3>("<linearVelocity>k__BackingField");
    private static VRRig? owner;
    private static object? room;
    private static float nextCatalog, nextRelease, nextPrepare;
    private static int selection;
    private static bool preparing, prepareLeft;
    private static int prepareIndex, previousIndex;
    private static float preparedAt, prepareExpires;
    internal static string Status { get; private set; } = "Waiting for the throwable catalog.";
    internal static IReadOnlyList<Entry> Entries { get { Refresh(); return entries; } }
    internal static Entry? Selected { get { Refresh(); return entries.Count == 0 ? null : entries[Mathf.Clamp(selection, 0, entries.Count - 1)]; } }

    [MenuButton("Select Projectile", ButtonType.Press, Category = "Settings", Order = 330, Notify = false)]
    public static void Next()
    {
        Refresh();
        if (entries.Count == 0) { CreativeTools.Notice(Status); return; }
        selection = (selection + 1) % entries.Count;
        CreativeTools.Notice("Projectile: " + entries[selection].Name);
    }
    internal static void Refresh()
    {
        if (owner != VRRig.LocalRig || !ReferenceEquals(room, Photon.Pun.PhotonNetwork.CurrentRoom))
        {
            CancelPending();
            owner = VRRig.LocalRig; room = Photon.Pun.PhotonNetwork.CurrentRoom;
            entries.Clear(); loads.Clear(); nextCatalog = nextRelease = nextPrepare = 0f;
        }
        if (entries.Count != 0 || Time.unscaledTime < nextCatalog) return;
        nextCatalog = Time.unscaledTime + 2f;
        var controller = CosmeticsController.instance;
        if (owner == null || controller == null || !controller.v2_allCosmeticsInfoAssetRef_isLoaded || controller.v2_allCosmetics == null) return;
        foreach (var item in controller.v2_allCosmetics)
        {
            if (!item.isThrowable || string.IsNullOrEmpty(item.playFabID) || entries.Any(e => e.Index == item.throwableIndex)) continue;
            string name = string.IsNullOrWhiteSpace(item.displayName) ? item.playFabID : item.displayName.Trim();
            entries.Add(new Entry(item.playFabID, name, item.throwableIndex));
        }
        entries.Sort((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase));
        Status = entries.Count == 0 ? "No throwables are available in the loaded catalog." : entries.Count + " projectile choices available.";
    }
    internal static Entry? Find(string name)
    {
        Refresh();
        string wanted = name.Replace(" ", "");
        var result = entries.FirstOrDefault(e => e.Id == name || string.Equals(e.Name.Replace(" ", ""), wanted, StringComparison.OrdinalIgnoreCase)) ??
            entries.FirstOrDefault(e => e.Name.Replace(" ", "").IndexOf(wanted, StringComparison.OrdinalIgnoreCase) >= 0);
        if (result == null && entries.Count > 0) Status = name + " is not available in the current throwable catalog.";
        return result;
    }
    internal static SnowballThrowable? Resolve(Entry? entry, bool left)
    {
        if (entry == null) return null;
        if (!CosmeticsV2Spawner_Dirty.isPrepared)
        {
            if (Time.unscaledTime >= nextPrepare && VRRigCache.Instance != null && CosmeticsV2Spawner_Dirty._gVRRigDatas.Count == 0)
            {
                nextPrepare = Time.unscaledTime + 5f;
                try { CosmeticsV2Spawner_Dirty.PrepareLoadOpInfos(); }
                catch (Exception ex) { Status = "Throwable preparation: " + ex.GetType().Name; return null; }
            }
            Status = "Waiting for the game's throwable loader.";
            return null;
        }
        var maker = left ? SnowballMaker.leftHandInstance : SnowballMaker.rightHandInstance;
        if (maker == null) { Status = "Waiting for the selected hand's throwable maker."; return null; }
        if (maker.snowballs != null)
            foreach (var item in maker.snowballs)
                if (item != null && item.throwableMakerIndex == entry.Index && item.projectilePrefab != null) return item;
        if (owner?.cosmeticsObjectRegistry != null && (!loads.TryGetValue(entry.Id, out float next) || Time.unscaledTime >= next))
        {
            loads[entry.Id] = Time.unscaledTime + 5f;
            string id = CosmeticsV2Spawner_Dirty.GetPlayfabIdFromThrowableIndex(left, entry.Index, out string mapped) && !string.IsNullOrEmpty(mapped) ? mapped : entry.Id;
            owner.cosmeticsObjectRegistry.Cosmetic(id);
        }
        Status = "Loading " + entry.Name + " for the " + (left ? "left" : "right") + " hand.";
        return null;
    }
    internal static bool Release(Entry? entry, bool left, Vector3? aimedVelocity = null)
    {
        Refresh();
        if (Time.unscaledTime < nextRelease) { Status = "Waiting for the throwable interval."; return false; }
        var selected = Resolve(entry, left);
        var maker = left ? SnowballMaker.leftHandInstance : SnowballMaker.rightHandInstance;
        var equipment = EquipmentInteractor.instance;
        if (selected == null || maker?.velocityEstimator == null || equipment == null || owner?.Creator?.IsLocal != true) return false;
        if ((left ? equipment.disableLeftGrab : equipment.disableRightGrab) || (left ? equipment.leftHandHeldEquipment : equipment.rightHandHeldEquipment) != null)
        { Status = "The selected hand is occupied or grabbing is disabled."; return false; }
        int material = -1;
        if (selected.matDataIndexes != null)
            foreach (int candidate in selected.matDataIndexes)
                if (CosmeticsV2Spawner_Dirty.GetThrowableIDFromMaterialIndex(left, candidate, out string id) &&
                    (id == entry!.Id || CosmeticsV2Spawner_Dirty.GetPlayfabIdFromThrowableIndex(left, entry.Index, out string handId) && id == handId)) { material = candidate; break; }
        if (material < 0) { Status = "The hand's throwable material mapping is not ready."; return false; }
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            if (!preparing || prepareLeft != left || prepareIndex != entry!.Index)
            {
                CancelPending();
                preparing = true; prepareLeft = left; prepareIndex = entry!.Index;
                previousIndex = left ? owner.LeftThrowableProjectileIndex : owner.RightThrowableProjectileIndex;
                if (left) owner.LeftThrowableProjectileIndex = entry.Index; else owner.RightThrowableProjectileIndex = entry.Index;
                preparedAt = Time.unscaledTime + .3f; prepareExpires = Time.unscaledTime + 2f;
                PortTools.Register(CancelPending);
            }
            if (Time.unscaledTime < preparedAt) { Status = "Preparing the hand's projectile state for other players."; return false; }
        }
        nextRelease = Time.unscaledTime + 0.25f;
        if (!maker.TryCreateSnowball(material, out var throwable) || throwable == null) { Status = "The game could not create this throwable."; return false; }
        var estimator = maker.velocityEstimator;
        Vector3 previous = estimator.linearVelocity;
        bool released = false;
        try
        {
            if (!throwable.IsMine() || throwable.throwableMakerIndex != entry!.Index) { Status = "The game rejected throwable ownership."; return false; }
            if (aimedVelocity is { } aim && CreativeTools.Finite(aim))
            {
                Vector3 body = CreativeTools.Body.linearVelocity;
                Velocity(estimator) = body + Vector3.ClampMagnitude(aim - body, Mathf.Max(0f, throwable.maxLinSpeed)) / Mathf.Max(0.01f, throwable.linSpeedMultiplier);
            }
            throwable.velocityEstimator = estimator;
            var hand = left ? equipment.leftHand : equipment.rightHand;
            if (hand != null) released = throwable.OnRelease(null!, hand);
            Status = released ? entry.Name + ": native release requested." : "The game rejected the release.";
            return released;
        }
        finally
        {
            Velocity(estimator) = previous;
            if (throwable != null && (!released || throwable.gameObject.activeSelf)) throwable.SetSnowballActiveLocal(false);
            CancelPending();
        }
    }
    internal static void Tick()
    {
        if (preparing && (Time.unscaledTime >= prepareExpires || owner != VRRig.LocalRig || !ReferenceEquals(room, Photon.Pun.PhotonNetwork.CurrentRoom))) CancelPending();
    }
    internal static void CancelPending()
    {
        if (!preparing) return;
        preparing = false;
        if (owner == null || EquipmentInteractor.instance == null) return;
        var held = prepareLeft ? EquipmentInteractor.instance.leftHandHeldEquipment : EquipmentInteractor.instance.rightHandHeldEquipment;
        if (held != null) return;
        if (prepareLeft && owner.LeftThrowableProjectileIndex == prepareIndex) owner.LeftThrowableProjectileIndex = previousIndex;
        if (!prepareLeft && owner.RightThrowableProjectileIndex == prepareIndex) owner.RightThrowableProjectileIndex = previousIndex;
    }
}
