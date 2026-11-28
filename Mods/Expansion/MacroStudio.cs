// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Newtonsoft.Json;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class MacroStudio : ExpansionWindowFeature
{
    private readonly List<string> playlist = new();
    private readonly List<float> events = new();
    private string status = "Original recordings are preserved. Edits save a separate copy.";
    private float cursor, nextRender;
    private bool running, wasPlaying;
    private int queueIndex, nextEvent, other;
    private Camera? camera;
    private RenderTexture? texture;
    private Transform? marker;
    protected override void Setup()
    {
        OpenWindow(872800 + Array.IndexOf(Modes, Mode), Mode);
        marker = CreativeTools.Marker("Macro Keyframe Marker", 0.08f); Objects.Add(marker.gameObject);
        if (Mode == "Macro Route Camera")
        {
            var obj = new GameObject("ChudOS Macro Camera"); Objects.Add(obj); camera = obj.AddComponent<Camera>(); camera.enabled = false;
            texture = new RenderTexture(320, 180, 16); camera.targetTexture = texture;
        }
    }
    protected override void Tick()
    {
        var data = MacroManager.Selected;
        if (running && wasPlaying && !MacroManager.IsPlaying)
        {
            queueIndex++; if (queueIndex >= playlist.Count) running = false; else PlayQueued();
        }
        wasPlaying = MacroManager.IsPlaying;
        if (data == null || data.Frames.Count < 2) return;
        float time = MacroManager.IsPlaying ? MacroManager.PlaybackTime : cursor;
        int index = data.Frames.FindLastIndex(f => f.Time <= time); index = Mathf.Clamp(index, 0, data.Frames.Count - 1);
        Vector3 point = Position(data.Frames[index].Body);
        if (marker != null) marker.position = point;
        if (camera != null && Time.unscaledTime >= nextRender)
        {
            nextRender = Time.unscaledTime + Beta4Preferences.MacroCameraInterval; camera.transform.position = point + Vector3.up * 1.4f - CreativeTools.Head.forward * 2f; camera.transform.LookAt(point); camera.Render();
        }
        if (Mode == "Sound Marker Event Tracks" && MacroManager.IsPlaying)
        {
            while (nextEvent < events.Count && time >= events[nextEvent]) { CreativeTools.Notice("Macro marker " + events[nextEvent].ToString("F2") + "s"); GorillaTagger.Instance.offlineVRRig.PlayHandTapLocal(66, false, 0.2f); nextEvent++; }
        }
        else nextEvent = 0;
    }
    private void PlayQueued()
    {
        int index = MacroManager.Recordings.FindIndex(r => r.File == playlist[queueIndex]);
        if (index < 0) { status = "A playlist recording is missing."; running = false; return; }
        int selected = MacroManager.Recordings.IndexOf(MacroManager.Selected!); MacroManager.Select(index - selected); MacroManager.Play();
        if (!MacroManager.IsPlaying) { running = false; status = "Playback was rejected. Check starting range, room and conflicts."; }
    }
    private static Vector3 Position(float[] a) => a.Length == 3 ? new Vector3(a[0], a[1], a[2]) : Vector3.zero;
    private static MacroManager.RecordingData Copy(MacroManager.RecordingData data) => JsonConvert.DeserializeObject<MacroManager.RecordingData>(JsonConvert.SerializeObject(data))!;
    private void SaveCopy(MacroManager.RecordingData data, string suffix, bool compressed = false)
    {
        if (MacroManager.IsPlaying || MacroManager.Recording) { status = "Stop recording and playback before saving."; return; }
        data.Name += " " + suffix;
        if (!MacroManager.Valid(data)) { status = "The edited recording failed validation."; return; }
        Directory.CreateDirectory(MacroManager.Folder);
        string path = Path.Combine(MacroManager.Folder, Guid.NewGuid().ToString("N") + (compressed ? ".macro" : ".json"));
        MacroManager.WriteRecording(data, path, compressed); MacroManager.Reload(); status = "Saved a separate " + suffix + " copy.";
    }
    private void Mirror()
    {
        if (MacroManager.Selected == null) return;
        var copy = Copy(MacroManager.Selected); float origin = copy.Frames[0].Body[0];
        foreach (var frame in copy.Frames)
        {
            foreach (var point in new[] { frame.Body, frame.LeftPosition, frame.RightPosition, frame.HeadPosition }) if (point.Length == 3) point[0] = origin * 2f - point[0];
            if (frame.Velocity.Length == 3) frame.Velocity[0] = -frame.Velocity[0];
            foreach (var rotation in new[] { frame.LeftRotation, frame.RightRotation, frame.HeadRotation, frame.RigRotation }) if (rotation.Length == 4) { rotation[1] = -rotation[1]; rotation[2] = -rotation[2]; }
            (frame.LeftPosition, frame.RightPosition) = (frame.RightPosition, frame.LeftPosition); (frame.LeftRotation, frame.RightRotation) = (frame.RightRotation, frame.LeftRotation);
            (frame.LeftGrip, frame.RightGrip) = (frame.RightGrip, frame.LeftGrip); (frame.LeftTrigger, frame.RightTrigger) = (frame.RightTrigger, frame.LeftTrigger);
        }
        SaveCopy(copy, "Mirrored");
    }
    private void Reverse()
    {
        if (MacroManager.Selected == null) return;
        var copy = Copy(MacroManager.Selected); float duration = copy.Frames[^1].Time;
        copy.Frames.Reverse();
        foreach (var frame in copy.Frames) { frame.Time = duration - frame.Time; for (int i = 0; i < frame.Velocity.Length; i++) frame.Velocity[i] = -frame.Velocity[i]; }
        SaveCopy(copy, "Reversed");
    }
    private void Blend()
    {
        if (MacroManager.Selected == null || MacroManager.Recordings.Count < 2) return;
        var copy = Copy(MacroManager.Selected); var second = Copy(MacroManager.Recordings[Mathf.Clamp(other, 0, MacroManager.Recordings.Count - 1)]);
        if (copy.Frames.Count + second.Frames.Count + 20 > 2400) { status = "Combined recording would exceed the frame limit."; return; }
        var end = copy.Frames[^1]; var begin = second.Frames[0]; float offset = end.Time + 1f;
        for (int step = 1; step < 20; step++)
        {
            float t = step / 20f;
            var frame = JsonConvert.DeserializeObject<MacroManager.Frame>(JsonConvert.SerializeObject(end))!;
            frame.Time = end.Time + t;
            BlendValues(frame.Body, end.Body, begin.Body, t); BlendValues(frame.LeftPosition, end.LeftPosition, begin.LeftPosition, t); BlendValues(frame.RightPosition, end.RightPosition, begin.RightPosition, t); BlendValues(frame.HeadPosition, end.HeadPosition, begin.HeadPosition, t);
            BlendRotation(frame.LeftRotation, end.LeftRotation, begin.LeftRotation, t); BlendRotation(frame.RightRotation, end.RightRotation, begin.RightRotation, t); BlendRotation(frame.HeadRotation, end.HeadRotation, begin.HeadRotation, t); BlendRotation(frame.RigRotation, end.RigRotation, begin.RigRotation, t);
            copy.Frames.Add(frame);
        }
        foreach (var frame in second.Frames) { frame.Time += offset; copy.Frames.Add(frame); }
        copy.HasRigPose &= second.HasRigPose; SaveCopy(copy, "Blended");
    }
    private static void BlendValues(float[] output, float[] a, float[] b, float t) { if (output.Length != a.Length || a.Length != b.Length) return; for (int i = 0; i < output.Length; i++) output[i] = Mathf.Lerp(a[i], b[i], t); }
    private static void BlendRotation(float[] output, float[] a, float[] b, float t)
    {
        if (output.Length != 4 || a.Length != 4 || b.Length != 4) return;
        var q = Quaternion.Slerp(new Quaternion(a[0], a[1], a[2], a[3]), new Quaternion(b[0], b[1], b[2], b[3]), t); output[0] = q.x; output[1] = q.y; output[2] = q.z; output[3] = q.w;
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status); var data = MacroManager.Selected;
        if (MenuHelper.Button("Next Macro")) MacroManager.Select(1);
        if (data == null) { MenuHelper.Label("Select or record a macro first."); GUI.DragWindow(); return; }
        MenuHelper.Label(data.Name); cursor = MenuHelper.Slider(cursor, 0f, data.Frames[^1].Time);
        if (Mode == "Macro Playlists")
        {
            if (playlist.Count < 32 && MenuHelper.Button("Append Selected")) playlist.Add(data.File);
            foreach (string item in playlist) MenuHelper.Label(Path.GetFileName(item));
            if (playlist.Count > 0 && MenuHelper.Button("Play Playlist")) { queueIndex = 0; running = true; PlayQueued(); }
            if (MenuHelper.Button("Stop Playlist")) { running = false; MacroManager.Stop(); }
        }
        if (Mode is "Keyframe Markers" or "Sound Marker Event Tracks")
        {
            if (events.Count < 128 && MenuHelper.Button("Add Marker At Cursor")) { events.Add(cursor); events.Sort(); }
            foreach (float time in events) MenuHelper.Label(time.ToString("F2") + "s");
            string path = data.File + ".markers.json";
            if (MenuHelper.Button("Save Markers")) File.WriteAllText(path, JsonConvert.SerializeObject(events));
            if (MenuHelper.Button("Load Markers") && File.Exists(path) && new FileInfo(path).Length < 8192) { var loaded = JsonConvert.DeserializeObject<float[]>(File.ReadAllText(path)); events.Clear(); if (loaded != null) events.AddRange(loaded.Where(t => !float.IsNaN(t) && !float.IsInfinity(t) && t >= 0 && t <= data.Frames[^1].Time).Take(128).OrderBy(t => t)); }
        }
        if (Mode == "Mirrored Macro Copies" && MenuHelper.Button("Save Mirrored Copy")) Mirror();
        if (Mode == "Reversed Macro Copies" && MenuHelper.Button("Save Reversed Copy")) Reverse();
        if (Mode == "Transition Blending") { other = Mathf.RoundToInt(MenuHelper.Slider(other, 0, MacroManager.Recordings.Count - 1)); MenuHelper.Label("Blend to: " + MacroManager.Recordings[other].Name); if (MenuHelper.Button("Save Blended Copy")) Blend(); }
        if (Mode == "Macro Route Camera" && texture != null) GUILayout.Label(texture, GUILayout.Width(320), GUILayout.Height(180));
        if (Mode == "Lap Analytics")
        {
            float distance = 0; for (int i = 1; i < data.Frames.Count; i++) distance += Vector3.Distance(Position(data.Frames[i - 1].Body), Position(data.Frames[i].Body));
            MenuHelper.Label($"Duration {data.Frames[^1].Time:F2}s | Distance {distance:F2}m | Mean {distance / Mathf.Max(0.01f, data.Frames[^1].Time):F2}m/s");
            foreach (float time in events) MenuHelper.Label("Split at " + time.ToString("F2") + "s");
        }
        if (Mode == "Integrity Checker") MenuHelper.Label("Valid: " + MacroManager.Valid(data) + " | Frames: " + data.Frames.Count + " | Format: " + data.ImportFormat + " | Rig pose: " + data.HasRigPose);
        if (Mode == "Format Exporter")
        {
            if (MenuHelper.Button("Export Native JSON Copy")) { var copy = Copy(data); copy.ImportFormat = ""; SaveCopy(copy, "Native"); }
            if (MenuHelper.Button("Export Compressed .macro Copy")) SaveCopy(Copy(data), "Compressed", true);
            if (MenuHelper.Button("Export Poison JSON Copy")) { var copy = Copy(data); copy.ImportFormat = "Poison"; SaveCopy(copy, "Poison"); }
        }
        GUI.DragWindow();
    }
    protected override void Cleanup() { if (running) MacroManager.Stop(); if (camera != null) camera.targetTexture = null; if (texture != null) { texture.Release(); Destroy(texture); } base.Cleanup(); }
    private static readonly string[] Modes = { "Macro Playlists", "Keyframe Markers", "Mirrored Macro Copies", "Reversed Macro Copies", "Transition Blending", "Macro Route Camera", "Sound Marker Event Tracks", "Lap Analytics", "Integrity Checker", "Format Exporter" };
    [MenuButton("Macro Playlists", ButtonType.Toggle, Category = "Macros", Order = 1700, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start0() => Enable<MacroStudio>("Macro Playlists");
    [MenuDisable("Macro Playlists")]
    public static void Stop0() => Disable("Macro Playlists");
    [MenuButton("Keyframe Markers", ButtonType.Toggle, Category = "Macros", Order = 1701, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start1() => Enable<MacroStudio>("Keyframe Markers");
    [MenuDisable("Keyframe Markers")]
    public static void Stop1() => Disable("Keyframe Markers");
    [MenuButton("Mirrored Macro Copies", ButtonType.Toggle, Category = "Macros", Order = 1702, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start2() => Enable<MacroStudio>("Mirrored Macro Copies");
    [MenuDisable("Mirrored Macro Copies")]
    public static void Stop2() => Disable("Mirrored Macro Copies");
    [MenuButton("Reversed Macro Copies", ButtonType.Toggle, Category = "Macros", Order = 1703, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start3() => Enable<MacroStudio>("Reversed Macro Copies");
    [MenuDisable("Reversed Macro Copies")]
    public static void Stop3() => Disable("Reversed Macro Copies");
    [MenuButton("Transition Blending", ButtonType.Toggle, Category = "Macros", Order = 1704, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start4() => Enable<MacroStudio>("Transition Blending");
    [MenuDisable("Transition Blending")]
    public static void Stop4() => Disable("Transition Blending");
    [MenuButton("Macro Route Camera", ButtonType.Toggle, Category = "Macros", Order = 1705, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start5() => Enable<MacroStudio>("Macro Route Camera");
    [MenuDisable("Macro Route Camera")]
    public static void Stop5() => Disable("Macro Route Camera");
    [MenuButton("Sound Marker Event Tracks", ButtonType.Toggle, Category = "Macros", Order = 1706, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start6() => Enable<MacroStudio>("Sound Marker Event Tracks");
    [MenuDisable("Sound Marker Event Tracks")]
    public static void Stop6() => Disable("Sound Marker Event Tracks");
    [MenuButton("Lap Analytics", ButtonType.Toggle, Category = "Macros", Order = 1707, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start7() => Enable<MacroStudio>("Lap Analytics");
    [MenuDisable("Lap Analytics")]
    public static void Stop7() => Disable("Lap Analytics");
    [MenuButton("Integrity Checker", ButtonType.Toggle, Category = "Macros", Order = 1708, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start8() => Enable<MacroStudio>("Integrity Checker");
    [MenuDisable("Integrity Checker")]
    public static void Stop8() => Disable("Integrity Checker");
    [MenuButton("Format Exporter", ButtonType.Toggle, Category = "Macros", Order = 1709, runOption = RunOption.Once, Description = "Macro workshop extension. Original recordings are preserved and edits create validated copies.")]
    public static void Start9() => Enable<MacroStudio>("Format Exporter");
    [MenuDisable("Format Exporter")]
    public static void Stop9() => Disable("Format Exporter");
}
