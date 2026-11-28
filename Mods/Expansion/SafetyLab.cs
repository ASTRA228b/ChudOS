// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
using GorillaTagScripts;
namespace ChudOS.Mods.Expansion;
internal sealed class SafetyLab : ExpansionWindowFeature
{
    private readonly Dictionary<Renderer, bool> renderers = new();
    private readonly Dictionary<AudioSource, (float Original, float Applied)> volumes = new();
    private readonly Dictionary<BuilderPiece, (BuilderTable Table, int Id)> hiddenBlocks = new();
    private readonly List<Beta4PeakLimiter> filters = new();
    private readonly List<GameObject> stress = new();
    private string status = "Local diagnostics and recovery. No crash packets or remote stress tests.";
    private Vector3 stable;
    private bool hasStable;
    private float next, lowSince = -1f;
    protected override void Setup() { OpenWindow(873300 + Array.IndexOf(Modes, Mode), Mode); stable = CreativeTools.Position; hasStable = ChudOS.Mods.Safety.NetworkSafety.Finite(stable); }
    protected override void Tick()
    {
        var body = CreativeTools.Body;
        if (Mode == "Physics State Watchdog" && (!ChudOS.Mods.Safety.NetworkSafety.Finite(body.linearVelocity) || !ChudOS.Mods.Safety.NetworkSafety.Finite(body.angularVelocity)))
        {
            body.linearVelocity = body.angularVelocity = Vector3.zero;
            if (hasStable) PortTools.Teleport(stable);
            status = "Recovered non-finite local physics state.";
        }
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 1f;
        if (ChudOS.Mods.Safety.NetworkSafety.Finite(CreativeTools.Position) && !Physics.CheckSphere(CreativeTools.Position, 0.12f, GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore)) { stable = CreativeTools.Position; hasStable = true; }
        switch (Mode)
        {
            case "Block Overload Recovery":
                if (Time.unscaledDeltaTime > 0.1f) { if (lowSince < 0) lowSince = Time.unscaledTime; }
                else lowSince = -1f;
                if (lowSince >= 0 && Time.unscaledTime - lowSince > 5f && BuilderBlockLib.TryGetTable(out var table))
                {
                    int batch = 0;
                    foreach (var piece in table.pieces)
                    {
                        if (piece == null || piece.isBuiltIntoTable || piece.heldByPlayerActorNumber > 0 || hiddenBlocks.ContainsKey(piece) || (piece.transform.position - CreativeTools.Position).sqrMagnitude > 144f) continue;
                        hiddenBlocks.Add(piece, (table, piece.pieceId)); table.builderRenderer.RemovePiece(piece); piece.gameObject.SetActive(false);
                        if (++batch >= 8) break;
                    }
                    status = "Locally hidden blocks: " + hiddenBlocks.Count;
                }
                break;
            case "Impact Sound Limiter":
                foreach (var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Take(128))
                {
                    string name = source.clip != null ? source.clip.name.ToLowerInvariant() : "";
                    if (!name.Contains("impact") && !name.Contains("tap") && !name.Contains("snowball")) continue;
                    if (!volumes.ContainsKey(source)) volumes.Add(source, (source.volume, Mathf.Min(source.volume, 0.2f)));
                    source.volume = volumes[source].Applied;
                }
                status = "Limited local impact sources: " + volumes.Count; break;
            case "Projectile Visual Limiter":
                var projectiles = UnityEngine.Object.FindObjectsByType<SlingshotProjectile>(FindObjectsSortMode.None);
                if (projectiles.Length > 64)
                    foreach (var projectile in projectiles.Skip(64).Take(32))
                        foreach (var renderer in projectile.GetComponentsInChildren<Renderer>()) { if (!renderers.ContainsKey(renderer)) renderers.Add(renderer, renderer.enabled); renderer.enabled = false; }
                status = "Projectiles: " + projectiles.Length + " | Locally hidden renderers: " + renderers.Count; break;
            case "Audio Peak Limiter":
                foreach (var source in UnityEngine.Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Take(64))
                    if (source.GetComponent<Beta4PeakLimiter>() == null) filters.Add(source.gameObject.AddComponent<Beta4PeakLimiter>());
                status = "Local peak filters: " + filters.Count; break;
            case "Spawn Safety Probe":
                bool blocked = Physics.CheckSphere(CreativeTools.Position, 0.25f, GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore);
                status = blocked ? "World geometry overlaps the local body probe." : "The local body probe is clear."; break;
            case "Experimental Readiness Check": status = "Room guard permits tools: " + ExperimentalRoomGuard.Allowed() + " | Host authority: " + ExperimentalRoomGuard.Allowed(true) + " | Tag status: " + (ChudOS.Mods.Safety.NetworkSafety.TagReadiness() ?? "ready"); break;
            case "Physics State Watchdog": status = "Physics is finite. Last stable position: " + stable; break;
        }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status);
        if (Mode == "Restore Last Stable Pose" && hasStable && MenuHelper.Button("Return To Last Stable Position")) PortTools.Teleport(stable);
        if (Mode == "Room Cleanup Audit" && MenuHelper.Button("Audit Local Helper Objects"))
        {
            int count = 0; foreach (var item in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsSortMode.None)) if (item.name.StartsWith("ChudOS", StringComparison.Ordinal)) count++;
            status = count + " active ChudOS helper transforms. This count includes expected active tools; nothing was deleted.";
        }
        if (Mode == "Local Stress-Test Lab")
        {
            MenuHelper.Label("Capped visual-only test: " + Beta4Preferences.StressLimit + " objects. Nothing is sent to the room.");
            if (stress.Count == 0 && MenuHelper.Button("Start Capped Local Test"))
            {
                for (int i = 0; i < Beta4Preferences.StressLimit; i++) stress.Add(Shape("Local Test", PrimitiveType.Cube, CreativeTools.Position + CreativeTools.Head.forward * 2f + new Vector3(i % 8, i / 8, 0) * 0.08f, Vector3.one * 0.04f));
            }
            if (MenuHelper.Button("Clear Local Test")) { foreach (var item in stress) { Objects.Remove(item); Destroy(item); } stress.Clear(); }
            MenuHelper.Label("Current frame: " + (Time.unscaledDeltaTime * 1000f).ToString("F2") + "ms");
        }
        GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        foreach (var pair in renderers) if (pair.Key != null) pair.Key.enabled = pair.Value;
        foreach (var pair in volumes) if (pair.Key != null && Mathf.Approximately(pair.Key.volume, pair.Value.Applied)) pair.Key.volume = pair.Value.Original;
        foreach (var pair in hiddenBlocks) if (pair.Key != null && pair.Key.pieceId == pair.Value.Id && pair.Key.GetTable() == pair.Value.Table && pair.Value.Table != null) { pair.Key.gameObject.SetActive(true); pair.Value.Table.builderRenderer.AddPiece(pair.Key); pair.Key.SetDirectRenderersVisible(pair.Value.Table.IsInBuilderZone()); }
        foreach (var filter in filters) if (filter != null) Destroy(filter);
        base.Cleanup();
    }
    private static readonly string[] Modes = { "Block Overload Recovery", "Impact Sound Limiter", "Projectile Visual Limiter", "Audio Peak Limiter", "Physics State Watchdog", "Room Cleanup Audit", "Spawn Safety Probe", "Experimental Readiness Check", "Restore Last Stable Pose", "Local Stress-Test Lab" };
    [MenuButton("Block Overload Recovery", ButtonType.Toggle, Category = "Safety", Order = 2000, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start0() => Enable<SafetyLab>("Block Overload Recovery");
    [MenuDisable("Block Overload Recovery")]
    public static void Stop0() => Disable("Block Overload Recovery");
    [MenuButton("Impact Sound Limiter", ButtonType.Toggle, Category = "Safety", Order = 2001, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start1() => Enable<SafetyLab>("Impact Sound Limiter");
    [MenuDisable("Impact Sound Limiter")]
    public static void Stop1() => Disable("Impact Sound Limiter");
    [MenuButton("Projectile Visual Limiter", ButtonType.Toggle, Category = "Safety", Order = 2002, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start2() => Enable<SafetyLab>("Projectile Visual Limiter");
    [MenuDisable("Projectile Visual Limiter")]
    public static void Stop2() => Disable("Projectile Visual Limiter");
    [MenuButton("Audio Peak Limiter", ButtonType.Toggle, Category = "Safety", Order = 2003, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start3() => Enable<SafetyLab>("Audio Peak Limiter");
    [MenuDisable("Audio Peak Limiter")]
    public static void Stop3() => Disable("Audio Peak Limiter");
    [MenuButton("Physics State Watchdog", ButtonType.Toggle, Category = "Safety", Order = 2004, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start4() => Enable<SafetyLab>("Physics State Watchdog");
    [MenuDisable("Physics State Watchdog")]
    public static void Stop4() => Disable("Physics State Watchdog");
    [MenuButton("Room Cleanup Audit", ButtonType.Toggle, Category = "Safety", Order = 2005, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start5() => Enable<SafetyLab>("Room Cleanup Audit");
    [MenuDisable("Room Cleanup Audit")]
    public static void Stop5() => Disable("Room Cleanup Audit");
    [MenuButton("Spawn Safety Probe", ButtonType.Toggle, Category = "Safety", Order = 2006, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start6() => Enable<SafetyLab>("Spawn Safety Probe");
    [MenuDisable("Spawn Safety Probe")]
    public static void Stop6() => Disable("Spawn Safety Probe");
    [MenuButton("Experimental Readiness Check", ButtonType.Toggle, Category = "Safety", Order = 2007, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start7() => Enable<SafetyLab>("Experimental Readiness Check");
    [MenuDisable("Experimental Readiness Check")]
    public static void Stop7() => Disable("Experimental Readiness Check");
    [MenuButton("Restore Last Stable Pose", ButtonType.Toggle, Category = "Safety", Order = 2008, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start8() => Enable<SafetyLab>("Restore Last Stable Pose");
    [MenuDisable("Restore Last Stable Pose")]
    public static void Stop8() => Disable("Restore Last Stable Pose");
    [MenuButton("Local Stress-Test Lab", ButtonType.Toggle, Category = "Safety", Order = 2009, runOption = RunOption.Once, Description = "Local diagnostic or recovery tool; restores owned changes on disable.")]
    public static void Start9() => Enable<SafetyLab>("Local Stress-Test Lab");
    [MenuDisable("Local Stress-Test Lab")]
    public static void Stop9() => Disable("Local Stress-Test Lab");
}
internal sealed class Beta4PeakLimiter : MonoBehaviour
{
    private void OnAudioFilterRead(float[] data, int channels)
    {
        for (int i = 0; i < data.Length; i++) data[i] = float.IsNaN(data[i]) || float.IsInfinity(data[i]) ? 0 : Math.Max(-0.8f, Math.Min(0.8f, data[i]));
    }
}
