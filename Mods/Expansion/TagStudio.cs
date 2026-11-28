// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Mods.Safety;
using ChudOS.Stuff;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class TagStudio : ExpansionWindowFeature
{
    private readonly HashSet<int> selected = new();
    private readonly Queue<string> attempts = new();
    private float next, scheduledAt, delay = 5f;
    private bool scheduled;
    private int requests;
    private Harmony? aimPatch;
    private LineRenderer? route;
    private static int aimActor = -1;
    private static bool aimEnabled;
    private static float lastShotSpeed = 20f;
    private int actor = -1;
    private string status = "Uses your existing Tag Method and Modded Tag Guard settings.";
    protected override void Setup()
    {
        OpenWindow(873500 + Array.IndexOf(Modes, Mode), Mode);
        route = Line("Tag Studio Guide");
        NetworkSafety.TagRequested += Request;
        if (Mode is "PaintBrawl Aim Assist" or "PaintBrawl Shot Predictor")
        {
            if (Mode == "PaintBrawl Aim Assist") aimEnabled = true; else route.positionCount = 24;
            aimPatch = new Harmony("ChudOS.Beta4." + (Mode == "PaintBrawl Aim Assist" ? "PaintAim" : "ShotPredict"));
            aimPatch.Patch(AccessTools.Method(typeof(SlingshotProjectile), "Launch"), prefix: new HarmonyMethod(typeof(TagStudio), nameof(Aim)));
        }
    }
    private void Request(VRRig target)
    {
        requests++; if (attempts.Count == 32) attempts.Dequeue(); attempts.Enqueue("Request: " + target.Creator?.NickName);
    }
    private static void Aim(Vector3 __0, ref Vector3 __1, NetPlayer __2)
    {
        if (__2 == null || !__2.IsLocal || __1.sqrMagnitude < 0.01f) return;
        lastShotSpeed = Mathf.Clamp(__1.magnitude, 1f, 100f);
        if (!aimEnabled || GorillaGameManager.instance is not GorillaPaintbrawlManager manager) return;
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.Creator?.ActorNumber != aimActor || !manager.LocalCanHit(NetworkSystem.Instance.LocalPlayer, rig.Creator)) continue;
            Vector3 direction = rig.headMesh.transform.position - __0;
            if (direction.sqrMagnitude > 0.01f) __1 = Vector3.Slerp(__1.normalized, direction.normalized, 0.65f) * __1.magnitude;
            break;
        }
    }
    protected override void Tick()
    {
        if (route == null) return;
        if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.1f;
        if (Mode == "PaintBrawl Aim Assist") aimActor = actor;
        if (Mode == "Round-Start Tag Scheduler" && (!scheduled || Time.unscaledTime < scheduledAt)) return;
        bool action = Mode is "Tag All Except" or "Selected-Player Tag Queue" or "Touch Tag" or "Defensive Touch Tag" or "Round-Start Tag Scheduler";
        if (action && !NetworkSafety.AllowTagMod(Mode)) return;
        VRRig? closest = null;
        foreach (var rig in VRRigCache.ActiveRigs)
        {
            if (rig == null || rig.isLocal || rig.isOfflineVRRig || rig.Creator == null) continue;
            float distance = (rig.transform.position - CreativeTools.Position).sqrMagnitude;
            if (!TagManager.IsTagged(rig) && (closest == null || distance < (closest.transform.position - CreativeTools.Position).sqrMagnitude)) closest = rig;
            bool include = Mode switch
            {
                "Tag All Except" => !selected.Contains(rig.Creator.ActorNumber),
                "Selected-Player Tag Queue" => selected.Contains(rig.Creator.ActorNumber),
                "Round-Start Tag Scheduler" => selected.Contains(rig.Creator.ActorNumber),
                "Touch Tag" => Mathf.Min((rig.transform.position - CreativeTools.Left.position).sqrMagnitude, (rig.transform.position - CreativeTools.Right.position).sqrMagnitude) < 0.5f,
                "Defensive Touch Tag" => Mathf.Min((rig.leftHandTransform.position - CreativeTools.Position).sqrMagnitude, (rig.rightHandTransform.position - CreativeTools.Position).sqrMagnitude) < 0.5f,
                _ => false
            };
            if (include) NetworkSafety.TryTag(rig);
            if (rig.Creator.ActorNumber == actor && Mode == "PaintBrawl Shot Predictor")
            {
                Vector3 origin = CreativeTools.Right.position, direction = (rig.headMesh.transform.position - origin).normalized;
                float duration = Mathf.Clamp(Vector3.Distance(origin, rig.headMesh.transform.position) / lastShotSpeed, 0.1f, 2f);
                for (int i = 0; i < 24; i++) { float t = duration * i / 23f; route.SetPosition(i, origin + direction * lastShotSpeed * t + Physics.gravity * (0.5f * t * t)); }
                status = "Ballistic estimate using the last local shot speed. Target distance: " + Vector3.Distance(CreativeTools.Right.position, rig.headMesh.transform.position).ToString("F1") + "m";
            }
        }
        if (Mode == "Infection Route Coach" && closest != null)
        {
            route.SetPosition(0, CreativeTools.Position); route.SetPosition(1, closest.transform.position);
            status = "Nearest untagged player: " + closest.Creator.NickName + ". Guide is a straight line, not a path through walls.";
        }
        if (Mode == "Tag Cooldown HUD" && GorillaGameManager.instance is GorillaTagManager tag) status = "Remaining tag cooldown: " + Math.Max(0, tag.tagCoolDown - (Time.time - tag.lastTag)).ToString("F2") + "s";
        if (Mode == "Round-Start Tag Scheduler" && scheduledAt > 0 && Time.unscaledTime - scheduledAt > 10f) scheduled = false;
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status); MenuHelper.Label("Requests observed: " + requests);
        if (Mode is "Tag All Except" or "Selected-Player Tag Queue" or "Round-Start Tag Scheduler" or "PaintBrawl Aim Assist" or "PaintBrawl Shot Predictor")
            foreach (var rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig.isLocal || rig.Creator == null) continue;
                int candidate = rig.Creator.ActorNumber;
                if (Mode.StartsWith("PaintBrawl", StringComparison.Ordinal)) { if (MenuHelper.Button(rig.Creator.NickName)) actor = candidate; }
                else { bool value = MenuHelper.Toggle(rig.Creator.NickName, selected.Contains(candidate)); if (value) selected.Add(candidate); else selected.Remove(candidate); }
            }
        if (Mode == "Round-Start Tag Scheduler")
        {
            delay = MenuHelper.Slider(delay, 1f, 30f); MenuHelper.Label("Delay: " + delay.ToString("F1") + "s");
            if (MenuHelper.Button("Schedule Selected Players")) { scheduledAt = Time.unscaledTime + delay; scheduled = true; }
            if (MenuHelper.Button("Cancel Schedule")) scheduled = false;
        }
        if (Mode == "Tag Attempt Monitor") foreach (string attempt in attempts) MenuHelper.Label(attempt);
        MenuHelper.Label("A submitted request is not confirmation that the game accepted a tag.");
        GUI.DragWindow();
    }
    protected override void Cleanup() { NetworkSafety.TagRequested -= Request; if (aimPatch != null) { aimPatch.UnpatchSelf(); if (Mode == "PaintBrawl Aim Assist") { aimEnabled = false; aimActor = -1; } } if (Mode is "Tag All Except" or "Selected-Player Tag Queue" or "Touch Tag" or "Defensive Touch Tag" or "Round-Start Tag Scheduler") NetworkSafety.CancelTag(); base.Cleanup(); }
    private static readonly string[] Modes = { "Tag All Except", "Selected-Player Tag Queue", "Touch Tag", "Defensive Touch Tag", "Round-Start Tag Scheduler", "PaintBrawl Aim Assist", "PaintBrawl Shot Predictor", "Tag Cooldown HUD", "Tag Attempt Monitor", "Infection Route Coach" };
    [MenuButton("Tag All Except", ButtonType.Toggle, Category = "Detected", Order = 2100, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start0() => Enable<TagStudio>("Tag All Except");
    [MenuDisable("Tag All Except")]
    public static void Stop0() => Disable("Tag All Except");
    [MenuButton("Selected-Player Tag Queue", ButtonType.Toggle, Category = "Detected", Order = 2101, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start1() => Enable<TagStudio>("Selected-Player Tag Queue");
    [MenuDisable("Selected-Player Tag Queue")]
    public static void Stop1() => Disable("Selected-Player Tag Queue");
    [MenuButton("Touch Tag", ButtonType.Toggle, Category = "Detected", Order = 2102, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start2() => Enable<TagStudio>("Touch Tag");
    [MenuDisable("Touch Tag")]
    public static void Stop2() => Disable("Touch Tag");
    [MenuButton("Defensive Touch Tag", ButtonType.Toggle, Category = "Detected", Order = 2103, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start3() => Enable<TagStudio>("Defensive Touch Tag");
    [MenuDisable("Defensive Touch Tag")]
    public static void Stop3() => Disable("Defensive Touch Tag");
    [MenuButton("Round-Start Tag Scheduler", ButtonType.Toggle, Category = "Detected", Order = 2104, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start4() => Enable<TagStudio>("Round-Start Tag Scheduler");
    [MenuDisable("Round-Start Tag Scheduler")]
    public static void Stop4() => Disable("Round-Start Tag Scheduler");
    [MenuButton("PaintBrawl Aim Assist", ButtonType.Toggle, Category = "Detected", Order = 2105, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start5() => Enable<TagStudio>("PaintBrawl Aim Assist");
    [MenuDisable("PaintBrawl Aim Assist")]
    public static void Stop5() => Disable("PaintBrawl Aim Assist");
    [MenuButton("PaintBrawl Shot Predictor", ButtonType.Toggle, Category = "Detected", Order = 2106, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start6() => Enable<TagStudio>("PaintBrawl Shot Predictor");
    [MenuDisable("PaintBrawl Shot Predictor")]
    public static void Stop6() => Disable("PaintBrawl Shot Predictor");
    [MenuButton("Tag Cooldown HUD", ButtonType.Toggle, Category = "Detected", Order = 2107, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start7() => Enable<TagStudio>("Tag Cooldown HUD");
    [MenuDisable("Tag Cooldown HUD")]
    public static void Stop7() => Disable("Tag Cooldown HUD");
    [MenuButton("Tag Attempt Monitor", ButtonType.Toggle, Category = "Detected", Order = 2108, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start8() => Enable<TagStudio>("Tag Attempt Monitor");
    [MenuDisable("Tag Attempt Monitor")]
    public static void Stop8() => Disable("Tag Attempt Monitor");
    [MenuButton("Infection Route Coach", ButtonType.Toggle, Category = "Detected", Order = 2109, runOption = RunOption.Once, Description = "Tag and PaintBrawl workshop; respects mode eligibility and the selected tag method.")]
    public static void Start9() => Enable<TagStudio>("Infection Route Coach");
    [MenuDisable("Infection Route Coach")]
    public static void Stop9() => Disable("Infection Route Coach");
}
