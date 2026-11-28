// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using ChudOS.Stuff;
using Photon.Pun;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class ExperimentalRoomGuard : MonoBehaviour
{
    internal static bool Guarded = true;
    private static bool warning;
    private static ExperimentalRoomGuard? instance;
    private void Awake() { instance = this; enabled = warning; }
    private void OnDestroy() { if (instance == this) instance = null; }
    private Rect window = new(150, 120, 600, 290);
    [MenuButton("Experimental Room Guard", ButtonType.Toggle, Category = "Settings", Order = 1200, DefaultEnabled = true, runOption = RunOption.Once, Description = "Require a private MODDED room for new experimental network tools. Disabling requires a large warning confirmation.")]
    public static void EnableGuard() { Guarded = true; warning = false; if (instance != null) instance.enabled = false; }
    [MenuDisable("Experimental Room Guard")]
    public static void DisableGuard() { warning = true; if (instance != null) instance.enabled = true; }
    internal static bool Allowed(bool master = false)
    {
        if (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom == null) return false;
        if (master && !PhotonNetwork.IsMasterClient) return false;
        if (!Guarded) return true;
        object mode = PhotonNetwork.CurrentRoom.CustomProperties["gameMode"];
        return !PhotonNetwork.CurrentRoom.IsVisible && mode is string text && text.IndexOf("MODDED", StringComparison.OrdinalIgnoreCase) >= 0;
    }
    private void OnGUI()
    {
        if (warning) window = GUI.Window(871401, window, Warning, "EXPERIMENTAL ROOM GUARD");
    }
    private void Warning(int id)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = 23, wordWrap = true }; style.normal.textColor = Color.red;
        GUILayout.Label("WARNING: EXPERIMENTAL NETWORK TOOLS", style);
        GUILayout.Label("Turning off this guard allows new experimental tools outside private MODDED rooms. They may disrupt gameplay or result in account penalties. Ownership and host requirements still apply.");
        if (GUILayout.Button("Keep protection enabled")) ButtonManager.SetEnabled("Experimental Room Guard", true);
        if (GUILayout.Button("I understand - disable the room guard")) { Guarded = false; warning = false; enabled = false; }
        GUI.DragWindow();
    }
}
