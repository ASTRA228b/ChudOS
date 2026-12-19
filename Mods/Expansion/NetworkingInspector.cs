// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Libraries;
using ChudOS.Mods.Spammers;
using ChudOS.Stuff;
using Photon.Pun;
using UnityEngine;
namespace ChudOS.Mods.Expansion;

internal sealed class NetworkingInspector : ExpansionWindowFeature
{
    private readonly List<string> rows = new();
    private float next;
    private Vector2 scroll;
    protected override void Setup() => OpenWindow(894200, Mode);
    protected override void Tick()
    {
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + .5f; rows.Clear();
        if (!PhotonNetwork.InRoom) { rows.Add("Not connected to a room."); return; }
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
        {
            var p = peer.CustomProperties;
            string version = p.TryGetValue(CompanionState.Key, out var v) && v is string text ? CompanionProtocol.Text(text, 48) : "legacy / not advertised";
            bool Enabled(string key) => p.TryGetValue(key, out var value) && value is true;
            rows.Add(CompanionProtocol.Text(peer.NickName, 32) + (peer.IsLocal ? " (you)" : "") + " | " + version +
                "\nMenu " + Enabled("chudos.menu.open.v1") + " | hands " + Enabled("chudos.hands.v1") +
                " | holdables " + Enabled("chudos.holdables.enabled.v1") + " | projectiles " + Enabled(SharedProjectiles.Key));
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label("Sharing requires compatible clients and opt-in on both sides.");
        MenuHelper.Label(SharedProjectiles.Status);
        scroll = GUILayout.BeginScrollView(scroll, GUILayout.Height(260));
        foreach (string row in rows) MenuHelper.Label(row);
        GUILayout.EndScrollView();
        GUI.DragWindow();
    }
    [MenuButton("Companion Network Inspector", ButtonType.Toggle, Category = "Room", Order = 3400, runOption = RunOption.Once, Description = "Inspect room sharing capabilities and projectile send status without sending gameplay commands.")]
    public static void StartInspector() => Enable<NetworkingInspector>("Companion Network Inspector");
    [MenuDisable("Companion Network Inspector")]
    public static void StopInspector() => Disable("Companion Network Inspector");
}
