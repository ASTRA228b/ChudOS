// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Core.Managers;
using ChudOS.Libraries;
using GorillaGameModes;
using Photon.Pun;
using UnityEngine;

namespace ChudOS.Mods.Safety;

internal static class NetworkSafety
{
    internal static event Action<VRRig>? TagRequested;
    internal static bool RPCProtection = true;
    internal static bool ModdedRoomGuard;
    private static readonly CallWindow Calls = new(4, 1f);
    private static readonly Dictionary<VRRig, float> Targets = new();
    private static Photon.Realtime.Room? room;
    private static float nextNotice;
    internal static bool ExtendedTags { get; private set; }
    internal static bool TagPending => pendingTarget != null;
    private static VRRig? pendingTarget, movedRig;
    private static Vector3 savedPosition, savedLeft, savedRight;
    private static Quaternion savedRotation;
    private static object? tagRoom;
    private static float tagDeadline, nextTagRequest;

    internal static void SetTagMethod(int index)
    {
        CancelTag();
        ExtendedTags = index == 1;
    }

    internal static bool AllowTagMod(string name)
    {
        bool allowed = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null;
        if (allowed && ModdedRoomGuard)
        {
            object? mode = PhotonNetwork.CurrentRoom!.CustomProperties["gameMode"];
            allowed = !PhotonNetwork.CurrentRoom.IsVisible && mode is string value && value.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
        }
        if (allowed) return true;
        ButtonManager.SetEnabled(name, false);
        if (Time.unscaledTime >= nextNotice)
        {
            nextNotice = Time.unscaledTime + 3f;
            SafetyMods.Toast(!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null ? "Join a room before using tag tools." : "Tag tools require a private MODDED room while Modded Tag Guard is on.");
        }
        return false;
    }

    internal static bool TryRPC()
    {
        if (!PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady || PhotonNetwork.LocalPlayer == null) return false;
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) Reset();
        return !RPCProtection || Calls.TryTake(Time.unscaledTime);
    }

    internal static string? TagReadiness()
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null || NetworkSystem.Instance == null || GorillaTagger.Instance == null) return "Join a room before using tag tools.";
        VRRig local = VRRig.LocalRig;
        var player = NetworkSystem.Instance.LocalPlayer;
        if (local == null || (!local.enabled && movedRig != local) || player == null) return "Tag tools need your normal local rig.";
        if (GorillaGameManager.instance is not GorillaTagManager manager) return "This game mode does not support tag tools.";
        if (!(ExtendedTags && NetworkSystem.Instance.IsMasterClient) && !manager.LocalIsTagged(player)) return "You must be tagged before tagging other players.";
        return null;
    }

    internal static string? TagRejection(VRRig? target)
    {
        string? readiness = TagReadiness();
        if (readiness != null) return readiness;
        VRRig local = VRRig.LocalRig;
        var manager = (GorillaTagManager)GorillaGameManager.instance;
        if (target == null || target == local || !target.gameObject.activeInHierarchy || target.isLocal || target.isOfflineVRRig || target.Creator == null) return "Select another active player.";
        if (!Finite(target.transform.position)) return "Player tracking is not ready.";
        if (manager.LocalIsTagged(target.Creator)) return "That player is already tagged.";
        if (ExtendedTags && NetworkSystem.Instance.IsMasterClient) return null;
        if (!manager.LocalCanTag(NetworkSystem.Instance.LocalPlayer, target.Creator)) return "That player cannot currently be tagged.";
        Transform left = GorillaTagger.Instance.leftHandTransform, right = GorillaTagger.Instance.rightHandTransform;
        if (left == null || right == null || !Finite(left.position) || !Finite(right.position) || !Finite(target.transform.position)) return "Player tracking is not ready.";
        if (ExtendedTags) return null;
        float reach = GorillaTagger.Instance.maxTagDistance;
        if (!Finite(reach) || reach <= 0f) return "Tag reach is not available.";
        reach = Mathf.Min(reach, 2f);
        float distance = Mathf.Min((left.position - target.transform.position).sqrMagnitude, (right.position - target.transform.position).sqrMagnitude);
        return distance <= reach * reach ? null : "The selected player is outside normal hand reach.";
    }

    internal static bool CanTagTarget(VRRig? target) => TagRejection(target) == null;
    private static float nextTagNotice;
    internal static bool TryTag(VRRig target, bool notify = false)
    {
        if (TagPending) return false;
        string? rejection = TagRejection(target);
        if (rejection != null)
        {
            if (notify && Time.unscaledTime >= nextTagNotice) { nextTagNotice = Time.unscaledTime + 3f; SafetyMods.Toast(rejection); }
            return false;
        }
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) Reset();
        float now = Time.unscaledTime;
        if (Targets.TryGetValue(target, out float next) && now < next) return false;
        if (!TryRPC()) return false;
        Targets[target] = now + 0.5f;
        if (ExtendedTags && NetworkSystem.Instance.IsMasterClient)
        {
            TagManager.Instance.AddInfected(target.Creator);
            TagRequested?.Invoke(target);
            return true;
        }
        if (ExtendedTags)
        {
            VRRig local = VRRig.LocalRig;
            if (local.leftHand.rigTarget == null || local.rightHand.rigTarget == null) return false;
            PortTools.Register(CancelTag, TickTag);
            movedRig = local;
            pendingTarget = target;
            tagRoom = PhotonNetwork.CurrentRoom;
            savedPosition = local.transform.position;
            savedRotation = local.transform.rotation;
            savedLeft = local.leftHand.rigTarget.position;
            savedRight = local.rightHand.rigTarget.position;
            tagDeadline = now + 0.75f;
            nextTagRequest = now + 0.15f;
            local.enabled = false;
            TickTag();
            return true;
        }
        GameMode.ReportTag(target.Creator);
        TagRequested?.Invoke(target);
        return true;
    }

    private static void TickTag()
    {
        try
        {
            VRRig? target = pendingTarget;
            if (!ExtendedTags || movedRig == null || target == null || !ReferenceEquals(tagRoom, PhotonNetwork.CurrentRoom) || !PhotonNetwork.InRoom || Time.unscaledTime >= tagDeadline || TagRejection(target) != null)
            {
                CancelTag();
                return;
            }
            Vector3 point = target.transform.position;
            movedRig.transform.position = point - Vector3.up * 3f;
            movedRig.leftHand.rigTarget.position = point;
            movedRig.rightHand.rigTarget.position = point;
            if (Time.unscaledTime < nextTagRequest || !TryRPC()) return;
            nextTagRequest = Time.unscaledTime + 0.1f;
            GameMode.ReportTag(target.Creator);
        TagRequested?.Invoke(target);
        }
        catch
        {
            CancelTag();
            throw;
        }
    }

    internal static void CancelTag()
    {
        if (movedRig != null)
        {
            movedRig.transform.SetPositionAndRotation(savedPosition, savedRotation);
            if (movedRig.leftHand.rigTarget != null) movedRig.leftHand.rigTarget.position = savedLeft;
            if (movedRig.rightHand.rigTarget != null) movedRig.rightHand.rigTarget.position = savedRight;
            movedRig.enabled = true;
        }
        movedRig = pendingTarget = null;
        tagRoom = null;
        PortTools.RemoveTick(TickTag);
    }

    internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    internal static bool Finite(Vector3 value) => Finite(value.x) && Finite(value.y) && Finite(value.z);

    internal static void Reset()
    {
        CancelTag();
        room = PhotonNetwork.CurrentRoom;
        Targets.Clear();
        Calls.Reset();
    }
}
