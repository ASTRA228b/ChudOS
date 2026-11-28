// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.Reflection;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Photon.Pun;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class NativeSceneTools : ExpansionWindowFeature
{
    private float next, phase;
    private int sent, typeId = -1, sound = 66, count = 8;
    private string status = "Hold the selected input to emit. Each tool has a bounded rate and session budget.";
    private Vector3 lastTrail;
    private GameEntity[] items = Array.Empty<GameEntity>();
    private float nextLookup;
    private readonly List<GameObject> preview = new();
    protected override void Setup() => OpenWindow(872300 + Array.IndexOf(Modes, Mode), Mode);
    protected override void Tick()
    {
        if (!ExperimentalRoomGuard.Allowed()) { Unavailable("requires the experimental room conditions."); return; }
        if (Time.unscaledTime >= nextLookup) { nextLookup = Time.unscaledTime + 2f; items = UnityEngine.Object.FindObjectsByType<GameEntity>(FindObjectsSortMode.None); }
        if (!Spammers.Contains(Mode) || !RG || Time.unscaledTime < next || sent >= 64) return;
        next = Time.unscaledTime + 0.5f;
        phase += 0.6f;
        Vector3 point = CreativeTools.Right.position;
        if (Mode.EndsWith("Gun", StringComparison.Ordinal) || Mode.EndsWith("Brush", StringComparison.Ordinal))
        {
            if (!GunLib.UpdateGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, out point)) return;
        }
        switch (Mode)
        {
            case "Block Trail":
                if ((CreativeTools.Position - lastTrail).sqrMagnitude < 0.04f) return;
                point = CreativeTools.Position - Vector3.up * 0.45f; lastTrail = CreativeTools.Position;
                goto case "Block Fountain";
            case "Block Fountain":
            case "Block Ring Brush":
            case "Block Spiral Brush":
                Vector3 at = point;
                if (Mode.Contains("Ring") || Mode.Contains("Spiral")) at += new Vector3(Mathf.Cos(phase), Mode.Contains("Spiral") ? (phase % 6f) * 0.1f : 0, Mathf.Sin(phase)) * 0.5f;
                if (BuilderBlockLib.TrySpawn(at, Quaternion.identity, Mode == "Block Fountain" ? Vector3.up * 3f : Vector3.zero)) sent++;
                break;
            case "SuperTag Item Emitter":
            case "SuperTag Item Gun":
                var manager = VRRig.LocalRig?.zoneEntity != null ? GameEntityManager.GetManagerForZone(VRRig.LocalRig.zoneEntity.currentZone) : null;
                if (manager == null || typeId < 0) { status = "Select an available item type in the window."; return; }
                manager.RequestCreateItem(typeId, point, CreativeTools.Right.rotation, 0L); sent++; status = "Requested item " + typeId; break;
            case "Blaster Pattern Emitter":
                bool fired = false;
                foreach (var blaster in UnityEngine.Object.FindObjectsByType<SIGadgetCooldownBlaster>(FindObjectsSortMode.None))
                {
                    var source = blaster.GetType().GetField("blaster", BindingFlags.NonPublic | BindingFlags.Public | BindingFlags.Instance)?.GetValue(blaster) as SIGadgetBlaster;
                    if (source?.gameEntity == null || !source.gameEntity.IsHeldOrSnappedByLocalPlayer) continue;
                    blaster.FireProjectile(source.NextFireId(), point, CreativeTools.Right.rotation); fired = true; break;
                }
                status = fired ? "Blaster request sent." : "Equip a cooldown blaster first.";
                if (fired) sent++; break;
            case "Impact Sound Sequencer": GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(sound, false, 0.25f); sent++; break;
            case "Water Splash Brush":
                var water = GorillaLocomotion.GTPlayer.Instance.waterParams;
                if (water != null && water.splashEffect != null)
                {
                    ObjectPools.instance.Instantiate(water.splashEffect, point, Quaternion.identity, 0.3f).GetComponent<WaterSplashEffect>().PlayEffect(false, true, 0.3f); sent++;
                }
                break;
            case "Custom Projectile Formation Designer":
                DrawFormation(point); sent++; break;
        }
    }
    private void DrawFormation(Vector3 center)
    {
        foreach (var obj in preview) if (obj != null) { Objects.Remove(obj); Destroy(obj); }
        preview.Clear();
        for (int i = 0; i < count; i++)
        {
            float angle = i * Mathf.PI * 2f / count;
            preview.Add(Shape("Formation Preview", PrimitiveType.Sphere, center + new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), 0) * 0.4f, Vector3.one * 0.04f));
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status); MenuHelper.Label("Requests this activation: " + sent + " / 64");
        if (MenuHelper.Button("Reset Session Budget")) sent = 0;
        if (Mode.StartsWith("SuperTag Item", StringComparison.Ordinal))
        {
            foreach (var item in items.Where(i => i != null).GroupBy(i => i.typeId).Take(24)) if (MenuHelper.Button(item.First().name)) typeId = item.Key;
        }
        if (Mode == "Custom Projectile Formation Designer")
        {
            count = Mathf.RoundToInt(MenuHelper.Slider(count, 3, 24));
            if (MenuHelper.Button("Preview Formation At Hand")) DrawFormation(CreativeTools.Right.position);
            if (MenuHelper.Button("Export Formation"))
            {
                var points = preview.Where(p => p != null).Select(p => new[] { p.transform.position.x - CreativeTools.Right.position.x, p.transform.position.y - CreativeTools.Right.position.y, p.transform.position.z - CreativeTools.Right.position.z });
                System.IO.File.WriteAllText(System.IO.Path.Combine(FileManager.RootFolder, "ProjectileFormation.json"), Newtonsoft.Json.JsonConvert.SerializeObject(points));
            }
        }
        if (Mode == "Impact Sound Sequencer") { sound = Mathf.RoundToInt(MenuHelper.Slider(sound, 0, 300)); MenuHelper.Label("Local hand-tap sound ID: " + sound); }
        if (Mode == "Elevator Director")
        {
            foreach (var elevator in UnityEngine.Object.FindObjectsByType<GRElevator>(FindObjectsSortMode.None))
            {
                MenuHelper.Label(elevator.name);
                if (MenuHelper.Button("Open " + elevator.name)) elevator.PressButton(4);
                if (MenuHelper.Button("Close " + elevator.name)) elevator.PressButton(5);
                for (int floor = 1; floor <= 3; floor++) if (MenuHelper.Button("Floor " + floor + " | " + elevator.name)) elevator.PressButton(floor);
            }
        }
        if (Mode == "Lava Round Director" && ExperimentalRoomGuard.Allowed(true))
        {
            foreach (var lava in UnityEngine.Object.FindObjectsByType<InfectionLavaController>(FindObjectsSortMode.None))
            {
                var field = lava.GetType().GetField("reliableState", BindingFlags.NonPublic | BindingFlags.Instance);
                object? state = field?.GetValue(lava); var value = state?.GetType().GetField("state");
                if (state == null || value == null || !value.FieldType.IsEnum) continue;
                foreach (string name in Enum.GetNames(value.FieldType))
                    if (MenuHelper.Button(name))
                    {
                        value.SetValue(state, Enum.Parse(value.FieldType, name));
                        state.GetType().GetField("stateStartTime")?.SetValue(state, PhotonNetwork.Time);
                        field!.SetValue(lava, state);
                        lava.GetType().GetMethod("SendSyncEvent", BindingFlags.NonPublic | BindingFlags.Instance)?.Invoke(lava, null);
                    }
            }
        }
        if (Mode == "Hit Target Director" && ExperimentalRoomGuard.Allowed(true))
        {
            foreach (var target in UnityEngine.Object.FindObjectsByType<HitTargetNetworkState>(FindObjectsSortMode.None)) if (MenuHelper.Button("Hit " + target.name)) target.TargetHit(target.transform.position, Vector3.up);
        }
        if (Mode == "PaintBrawl Match Director" && ExperimentalRoomGuard.Allowed(true) && GorillaGameManager.instance is GorillaPaintbrawlManager paint)
        {
            if (MenuHelper.Button("Reset Match")) paint.ResetGame();
            if (MenuHelper.Button("Randomize Teams")) paint.RandomizeTeams();
        }
        if (Ops.Contains(Mode) && !ExperimentalRoomGuard.Allowed(true)) MenuHelper.Label("Host authority is required for round changes.");
        GUI.DragWindow();
    }
    protected override void Cleanup() { GunLib.Hide(); base.Cleanup(); }
    private static readonly string[] Spammers = { "Block Trail", "Block Fountain", "Block Ring Brush", "Block Spiral Brush", "SuperTag Item Emitter", "SuperTag Item Gun", "Blaster Pattern Emitter", "Impact Sound Sequencer", "Water Splash Brush", "Custom Projectile Formation Designer" };
    private static readonly string[] Ops = { "Elevator Director", "Lava Round Director", "Hit Target Director", "PaintBrawl Match Director" };
    private static readonly string[] Modes = Spammers.Concat(Ops).ToArray();
    [MenuButton("Block Trail", ButtonType.Toggle, Category = "Spammers", Order = 1400, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start0() => Enable<NativeSceneTools>("Block Trail");
    [MenuDisable("Block Trail")]
    public static void Stop0() => Disable("Block Trail");
    [MenuButton("Block Fountain", ButtonType.Toggle, Category = "Spammers", Order = 1401, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start1() => Enable<NativeSceneTools>("Block Fountain");
    [MenuDisable("Block Fountain")]
    public static void Stop1() => Disable("Block Fountain");
    [MenuButton("Block Ring Brush", ButtonType.Toggle, Category = "Spammers", Order = 1402, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start2() => Enable<NativeSceneTools>("Block Ring Brush");
    [MenuDisable("Block Ring Brush")]
    public static void Stop2() => Disable("Block Ring Brush");
    [MenuButton("Block Spiral Brush", ButtonType.Toggle, Category = "Spammers", Order = 1403, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start3() => Enable<NativeSceneTools>("Block Spiral Brush");
    [MenuDisable("Block Spiral Brush")]
    public static void Stop3() => Disable("Block Spiral Brush");
    [MenuButton("SuperTag Item Emitter", ButtonType.Toggle, Category = "Spammers", Order = 1404, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start4() => Enable<NativeSceneTools>("SuperTag Item Emitter");
    [MenuDisable("SuperTag Item Emitter")]
    public static void Stop4() => Disable("SuperTag Item Emitter");
    [MenuButton("SuperTag Item Gun", ButtonType.Toggle, Category = "Spammers", Order = 1405, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start5() => Enable<NativeSceneTools>("SuperTag Item Gun");
    [MenuDisable("SuperTag Item Gun")]
    public static void Stop5() => Disable("SuperTag Item Gun");
    [MenuButton("Blaster Pattern Emitter", ButtonType.Toggle, Category = "Spammers", Order = 1406, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start6() => Enable<NativeSceneTools>("Blaster Pattern Emitter");
    [MenuDisable("Blaster Pattern Emitter")]
    public static void Stop6() => Disable("Blaster Pattern Emitter");
    [MenuButton("Impact Sound Sequencer", ButtonType.Toggle, Category = "Spammers", Order = 1407, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start7() => Enable<NativeSceneTools>("Impact Sound Sequencer");
    [MenuDisable("Impact Sound Sequencer")]
    public static void Stop7() => Disable("Impact Sound Sequencer");
    [MenuButton("Water Splash Brush", ButtonType.Toggle, Category = "Spammers", Order = 1408, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start8() => Enable<NativeSceneTools>("Water Splash Brush");
    [MenuDisable("Water Splash Brush")]
    public static void Stop8() => Disable("Water Splash Brush");
    [MenuButton("Custom Projectile Formation Designer", ButtonType.Toggle, Category = "Spammers", Order = 1409, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start9() => Enable<NativeSceneTools>("Custom Projectile Formation Designer");
    [MenuDisable("Custom Projectile Formation Designer")]
    public static void Stop9() => Disable("Custom Projectile Formation Designer");
    [MenuButton("Elevator Director", ButtonType.Toggle, Category = "OP", Order = 1410, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start10() => Enable<NativeSceneTools>("Elevator Director");
    [MenuDisable("Elevator Director")]
    public static void Stop10() => Disable("Elevator Director");
    [MenuButton("Lava Round Director", ButtonType.Toggle, Category = "OP", Order = 1411, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start11() => Enable<NativeSceneTools>("Lava Round Director");
    [MenuDisable("Lava Round Director")]
    public static void Stop11() => Disable("Lava Round Director");
    [MenuButton("Hit Target Director", ButtonType.Toggle, Category = "OP", Order = 1412, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start12() => Enable<NativeSceneTools>("Hit Target Director");
    [MenuDisable("Hit Target Director")]
    public static void Stop12() => Disable("Hit Target Director");
    [MenuButton("PaintBrawl Match Director", ButtonType.Toggle, Category = "OP", Order = 1413, runOption = RunOption.Once, Controls = "(RG)(RT)", Description = "Bounded native scene tool. Some effects are local previews; native items require the supported map and authority.")]
    public static void Start13() => Enable<NativeSceneTools>("PaintBrawl Match Director");
    [MenuDisable("PaintBrawl Match Director")]
    public static void Stop13() => Disable("PaintBrawl Match Director");
}
