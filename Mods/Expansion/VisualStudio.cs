// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class VisualStudio : ExpansionWindowFeature
{
    private readonly List<LineRenderer> lines = new();
    private readonly List<Transform> markers = new();
    private readonly Dictionary<Vector3Int, int> heat = new();
    private float next;
    private string status = "Local visual overlay.";
    protected override void Setup()
    {
        OpenWindow(873700 + Array.IndexOf(Modes, Mode), Mode);
        int count = Mode == "Photo Composition Grid" ? 4 : 18;
        for (int i = 0; i < count; i++) lines.Add(Line("Visual Overlay Line"));
        if (Mode == "Depth Slice Viewer") for (int i = 0; i < 24; i++) { var marker = CreativeTools.Marker("Depth Sample", 0.04f); markers.Add(marker); Objects.Add(marker.gameObject); }
    }
    protected override void Tick()
    {
        if (Mode == "Photo Composition Grid")
        {
            var head = CreativeTools.Head; Vector3 center = head.position + head.forward * 0.55f;
            for (int i = 0; i < 2; i++)
            {
                float offset = i == 0 ? -0.1f : 0.1f;
                lines[i].SetPosition(0, center + head.right * offset - head.up * 0.2f); lines[i].SetPosition(1, center + head.right * offset + head.up * 0.2f);
                lines[i + 2].SetPosition(0, center + head.up * offset - head.right * 0.3f); lines[i + 2].SetPosition(1, center + head.up * offset + head.right * 0.3f);
            }
            return;
        }
        if (Time.unscaledTime < next) return; next = Time.unscaledTime + 0.5f;
        if (Mode == "Surface Grid Overlay" && Physics.Raycast(CreativeTools.Right.position, CreativeTools.Right.forward, out var surface, 20f, GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers))
        {
            var rotation = Quaternion.FromToRotation(Vector3.up, surface.normal); Vector3 center = surface.point + surface.normal * 0.01f;
            for (int i = 0; i < 9; i++)
            {
                float d = (i - 4) * 0.1f;
                lines[i].SetPosition(0, center + rotation * new Vector3(d, 0, -0.4f)); lines[i].SetPosition(1, center + rotation * new Vector3(d, 0, 0.4f));
                lines[i + 9].SetPosition(0, center + rotation * new Vector3(-0.4f, 0, d)); lines[i + 9].SetPosition(1, center + rotation * new Vector3(0.4f, 0, d));
            }
        }
        if (Mode == "Light Source Viewer")
        {
            var lights = UnityEngine.Object.FindObjectsByType<Light>(FindObjectsSortMode.None).Take(18).ToArray(); status = "Visible light sources: " + lights.Length;
            for (int i = 0; i < lines.Count; i++) { lines[i].enabled = i < lights.Length; if (i >= lights.Length) continue; lines[i].SetPosition(0, CreativeTools.Left.position); lines[i].SetPosition(1, lights[i].transform.position); lines[i].startColor = lines[i].endColor = lights[i].color; }
        }
        if (Mode == "Movement Heatmap")
        {
            Vector3Int cell = Vector3Int.RoundToInt(CreativeTools.Position * 2f); heat.TryGetValue(cell, out int visits); heat[cell] = visits + 1;
            if (visits == 0 && markers.Count < 128) { var marker = CreativeTools.Marker("Heat Cell", 0.15f); marker.position = (Vector3)cell * 0.5f; markers.Add(marker); Objects.Add(marker.gameObject); }
            foreach (var marker in markers) { var key = Vector3Int.RoundToInt(marker.position * 2f); CreativeTools.Paint(marker.GetComponent<Renderer>(), Color.Lerp(Color.blue, Color.red, Mathf.Clamp01((heat.TryGetValue(key, out int n) ? n : 0) / 20f))); }
            status = "Sampled cells: " + heat.Count;
            if (heat.Count > 256) heat.Clear();
        }
        if (Mode == "Depth Slice Viewer")
        {
            for (int i = 0; i < markers.Count; i++)
            {
                Vector3 direction = (CreativeTools.Head.forward + CreativeTools.Head.right * ((i % 6 - 2.5f) * 0.12f) + CreativeTools.Head.up * ((i / 6 - 1.5f) * 0.12f)).normalized;
                bool hit = Physics.Raycast(CreativeTools.Head.position, direction, out var sample, 20f, GorillaLocomotion.GTPlayer.Instance.locomotionEnabledLayers);
                markers[i].gameObject.SetActive(hit);
                if (hit) { markers[i].position = sample.point - direction * 0.03f; CreativeTools.Paint(markers[i].GetComponent<Renderer>(), Color.HSVToRGB(sample.distance / 30f, 0.8f, 1f)); }
            }
        }
    }
    protected override void Window(int id) { MenuHelper.Label(status); if (Mode == "Movement Heatmap" && MenuHelper.Button("Clear Heatmap")) { foreach (var marker in markers) { Objects.Remove(marker.gameObject); Destroy(marker.gameObject); } markers.Clear(); heat.Clear(); } GUI.DragWindow(); }
    private static readonly string[] Modes = { "Surface Grid Overlay", "Light Source Viewer", "Photo Composition Grid", "Movement Heatmap", "Depth Slice Viewer" };
    [MenuButton("Surface Grid Overlay", ButtonType.Toggle, Category = "Visuals", Order = 2200, runOption = RunOption.Once, Description = "Local overlay with bounded geometry and throttled world queries.")]
    public static void Start0() => Enable<VisualStudio>("Surface Grid Overlay");
    [MenuDisable("Surface Grid Overlay")]
    public static void Stop0() => Disable("Surface Grid Overlay");
    [MenuButton("Light Source Viewer", ButtonType.Toggle, Category = "Visuals", Order = 2201, runOption = RunOption.Once, Description = "Local overlay with bounded geometry and throttled world queries.")]
    public static void Start1() => Enable<VisualStudio>("Light Source Viewer");
    [MenuDisable("Light Source Viewer")]
    public static void Stop1() => Disable("Light Source Viewer");
    [MenuButton("Photo Composition Grid", ButtonType.Toggle, Category = "Visuals", Order = 2202, runOption = RunOption.Once, Description = "Local overlay with bounded geometry and throttled world queries.")]
    public static void Start2() => Enable<VisualStudio>("Photo Composition Grid");
    [MenuDisable("Photo Composition Grid")]
    public static void Stop2() => Disable("Photo Composition Grid");
    [MenuButton("Movement Heatmap", ButtonType.Toggle, Category = "Visuals", Order = 2203, runOption = RunOption.Once, Description = "Local overlay with bounded geometry and throttled world queries.")]
    public static void Start3() => Enable<VisualStudio>("Movement Heatmap");
    [MenuDisable("Movement Heatmap")]
    public static void Stop3() => Disable("Movement Heatmap");
    [MenuButton("Depth Slice Viewer", ButtonType.Toggle, Category = "Visuals", Order = 2204, runOption = RunOption.Once, Description = "Local overlay with bounded geometry and throttled world queries.")]
    public static void Start4() => Enable<VisualStudio>("Depth Slice Viewer");
    [MenuDisable("Depth Slice Viewer")]
    public static void Stop4() => Disable("Depth Slice Viewer");
}
