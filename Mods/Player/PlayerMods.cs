// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
//
// This file is part of ChudOS.
// ChudOS is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License version 3,
// as published by the Free Software Foundation.
//
// ChudOS is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with ChudOS. If not, see <https://www.gnu.org/licenses/>.


using System.Collections.Generic;
using System.Linq;
using ChudOS.Libraries;
using ChudOS.Stuff;
using ChudOS.Core.Managers;
using GorillaGameModes;
using GorillaLocomotion;
using Photon.Pun;
using UnityEngine;

namespace ChudOS.Mods.Player;

public static class PlayerMods
{
    private static VRRig? gunTarget;
    [MenuButton("Body Tracers", ButtonType.Toggle, Category = "Player", Order = 0, runOption = RunOption.LateUpdate, Description = "Draw local tracers from your right hand to other players")]
    public static void BodyTracers() => PlayerESPRuntime.BodyTracers();

    [MenuDisable("Body Tracers")]
    public static void StopBodyTracers() => PlayerESPRuntime.ClearBodyTracers();

    [MenuButton("Bone ESP", ButtonType.Toggle, Category = "Player", Order = 1, runOption = RunOption.LateUpdate, Description = "Show other players' skeleton visuals")]
    public static void BoneESP() => PlayerESPRuntime.BoneESP();

    [MenuDisable("Bone ESP")]
    public static void StopBoneESP() => PlayerESPRuntime.ClearBoneESP();

    [MenuButton("2D Box ESP", ButtonType.Toggle, Category = "Player", Order = 2, runOption = RunOption.LateUpdate, Description = "Billboard outlines around players")]
    public static void BoxESP2D() => PlayerESPRuntime.BoxESP2D();

    [MenuDisable("2D Box ESP")]
    public static void StopBoxESP2D() => PlayerESPRuntime.ClearBoxESP2D();

    [MenuButton("3D Box ESP", ButtonType.Toggle, Category = "Player", Order = 3, runOption = RunOption.LateUpdate, Description = "Transparent 3D boxes around players")]
    public static void BoxESP3D() => PlayerESPRuntime.BoxESP3D();

    [MenuDisable("3D Box ESP")]
    public static void StopBoxESP3D() => PlayerESPRuntime.ClearBoxESP3D();

    [MenuButton("4D Box ESP", ButtonType.Toggle, Category = "Player", Order = 4, runOption = RunOption.LateUpdate, Description = "Thin transparent panels around players")]
    public static void BoxESP4D() => PlayerESPRuntime.BoxESP4D();

    [MenuDisable("4D Box ESP")]
    public static void StopBoxESP4D() => PlayerESPRuntime.ClearBoxESP4D();

    [MenuButton("Trails ESP", ButtonType.Toggle, Category = "Player", Order = 5, runOption = RunOption.LateUpdate, Description = "Show other players' recent movement trails")]
    public static void TrailsESP() => PlayerESPRuntime.TrailsESP();

    [MenuDisable("Trails ESP")]
    public static void StopTrailsESP() => PlayerESPRuntime.ClearTrailsESP();

    [MenuButton("Chams", ButtonType.Toggle, Category = "Player", Order = 6, runOption = RunOption.LateUpdate, Description = "Show solid-color highlights through walls")]
    public static void Chams() => PlayerESPRuntime.Chams();
    [MenuEnable("Chams")]
    public static void StartChams() => PortTools.Register(PlayerESPRuntime.ClearHighlights);
    [MenuDisable("Chams")]
    public static void StopChams() => PlayerESPRuntime.ClearChams();

    [MenuButton("Beacons", ButtonType.Toggle, Category = "Player", Order = 7, runOption = RunOption.LateUpdate, Description = "Show a vertical beacon above each remote player's head")]
    public static void Beacons() => PlayerESPRuntime.Beacons();
    [MenuEnable("Beacons")]
    public static void StartBeacons() => PortTools.Register(PlayerESPRuntime.ClearHighlights);
    [MenuDisable("Beacons")]
    public static void StopBeacons() => PlayerESPRuntime.ClearBeacons();

    [MenuButton("Tag Gun", ButtonType.Toggle, Category = "Detected", Order = 6, Description = "Aim and select a player; uses Settings > Tag Method")]
    public static void TG()
    {
        if (!ChudOS.Mods.Safety.NetworkSafety.AllowTagMod("Tag Gun")) { ChudOS.Mods.Safety.NetworkSafety.CancelTag(); GunLib.Hide(); return; }
        if (!PortTools.Ready || GunLib.AimHand == null) { ChudOS.Mods.Safety.NetworkSafety.CancelTag(); GunLib.Hide(); return; }
        bool grip = GunLib.AimPressed, trigger = GunLib.SelectPressed;
        if (GunLib.UpdateRigGun(GunLib.AimHand, grip, trigger, ref gunTarget) && gunTarget != null)
            ChudOS.Mods.Safety.NetworkSafety.TryTag(gunTarget, true);
        else ChudOS.Mods.Safety.NetworkSafety.CancelTag();
    }

    [MenuEnable("Tag Gun")]
    public static void TGStart()
    {
        ButtonManager.SetEnabled("Tag Self", false);
        ButtonManager.SetEnabled("Tag All", false);
        ButtonManager.SetEnabled("Tag Aura", false);
        PortTools.ClaimPointer("Tag Gun");
    }

    [MenuDisable("Tag Gun")]
    public static void TGStop() { ChudOS.Mods.Safety.NetworkSafety.CancelTag(); gunTarget = null; GunLib.Cleanup(); }

    [MenuButton("Tag Self", ButtonType.Toggle, Category = "Detected", Order = 7, Description = "Private modded tag room master only; does not teleport your rig")]
    public static void TagSelf()
    {
        if (!ChudOS.Mods.Safety.NetworkSafety.AllowTagMod("Tag Self")) return;
        ButtonManager.SetEnabled("Tag Self", false);
        if (NetworkSystem.Instance == null || VRRig.LocalRig == null || TagManager.IsTagged(VRRig.LocalRig)) return;
        if (!NetworkSystem.Instance.IsMasterClient || GorillaGameManager.instance is not GorillaTagManager)
        {
            ChudOS.Libraries.Notifications.NotifyLib.MessageToast("Tag Self requires the tag room master.", 3500);
            return;
        }
        if (NetworkSystem.Instance.LocalPlayer != null && ChudOS.Mods.Safety.NetworkSafety.TryRPC())
            TagManager.Instance.AddInfected(NetworkSystem.Instance.LocalPlayer);
    }

    [MenuEnable("Tag Self")]
    public static void TagSelfStart()
    {
        ButtonManager.SetEnabled("Tag Gun", false);
        ButtonManager.SetEnabled("Tag All", false);
        ButtonManager.SetEnabled("Tag Aura", false);
    }

    [MenuButton("Tag Aura", ButtonType.Toggle, Category = "Detected", Order = 8, Description = "Automatically tag eligible players using Settings > Tag Method")]
    public static void TagAura()
    {
        if (!ChudOS.Mods.Safety.NetworkSafety.AllowTagMod("Tag Aura")) return;
        TagNearby();
    }

    [MenuEnable("Tag Aura")]
    public static void TagAuraStart()
    {
        ButtonManager.SetEnabled("Tag Gun", false);
        ButtonManager.SetEnabled("Tag Self", false);
        ButtonManager.SetEnabled("Tag All", false);
    }
    [MenuDisable("Tag Aura")]
    public static void StopTagAura() => ChudOS.Mods.Safety.NetworkSafety.CancelTag();

    [MenuButton("Tag All", ButtonType.Toggle, Category = "Detected", Order = 9, Description = "Queue eligible players using Settings > Tag Method; Extended Reach includes distant players")]
    public static void TagAll()
    {
        if (!ChudOS.Mods.Safety.NetworkSafety.AllowTagMod("Tag All")) return;
        TagAllQueue.Tick();
    }

    [MenuEnable("Tag All")]
    public static void TagAllStart()
    {
        ButtonManager.SetEnabled("Tag Gun", false);
        ButtonManager.SetEnabled("Tag Self", false);
        ButtonManager.SetEnabled("Tag Aura", false);
        TagAllQueue.Start();
    }
    [MenuDisable("Tag All")]
    public static void StopTagAll() => TagAllQueue.Clear();

    private static void TagNearby()
    {
        if (VRRigCache.ActiveRigs == null) return;
        foreach (VRRig rig in VRRigCache.ActiveRigs)
            if (rig != null) ChudOS.Mods.Safety.NetworkSafety.TryTag(rig);
    }
}
