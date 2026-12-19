// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Stuff;
using Photon.Pun;
using UnityEngine;
using Hashtable = ExitGames.Client.Photon.Hashtable;
namespace ChudOS.Libraries;

internal static class CompanionState
{
    internal const string Key = "chudos.capabilities.v1";
    private static int flags;
    private static object? room;
    private static float next;
    internal static void Set(int bit, bool enabled) { int value = enabled ? flags | bit : flags & ~bit; if (value != flags) { flags = value; next = 0; } }
    internal static void Tick()
    {
        if (!ReferenceEquals(room, PhotonNetwork.CurrentRoom)) { room = PhotonNetwork.CurrentRoom; next = 0; }
        if (!PhotonNetwork.InRoom || Time.unscaledTime < next) return;
        next = Time.unscaledTime + 5f;
        string value = flags == 0 ? "" : "2|" + flags + "|" + Constantss.Build;
        var properties = PhotonNetwork.LocalPlayer.CustomProperties;
        if (flags == 0 && !properties.ContainsKey(Key)) return;
        if (!properties.TryGetValue(Key, out var previous) || !Equals(previous, value))
            PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { [Key] = value });
    }
    internal static bool Newer(int incoming, int previous) => CompanionProtocol.Newer(incoming, previous);
    internal static bool Valid(Vector3 point) => CreativeTools.Finite(point) && point.sqrMagnitude < 100000000f;
}
