// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using System.Runtime.CompilerServices;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Newtonsoft.Json;
using Photon.Voice;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class SoundWorkshop : ExpansionWindowFeature
{
    private readonly List<string> playlist = new();
    private readonly HashSet<string> favorites = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, float> gains = new(StringComparer.OrdinalIgnoreCase);
    private readonly Queue<string> queue = new();
    private static readonly ConditionalWeakTable<LocalVoice, Beta4NoiseGate> gates = new();
    private float start, end = 1f, gain = 1f, fade = 1f, nextVoice, crossStart = -1f;
    private AudioSource? previous;
    private string status = "Soundboard workshop. Clip edits export a new WAV file.";
    private bool advancing;
    protected override void Setup()
    {
        OpenWindow(873000 + Array.IndexOf(Modes, Mode), Mode);
        string path = Path.Combine(FileManager.RootFolder, "SoundFavorites.json");
        if (File.Exists(path) && new FileInfo(path).Length < 65536) favorites.UnionWith(JsonConvert.DeserializeObject<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>());
        SoundManager.ClipFinished += Finished;
        if (Mode == "Crossfade") ButtonManager.SetEnabled("Fade In Out", false);
        if (Mode == "Fade In Out") ButtonManager.SetEnabled("Crossfade", false);
        if (Mode == "Crossfade") { var obj = new GameObject("ChudOS Crossfade Tail"); Objects.Add(obj); previous = obj.AddComponent<AudioSource>(); previous.playOnAwake = false; previous.spatialBlend = 0; }
        if (Mode == "Loudness Normalization") Beta4AudioDSP.Normalize = true;
        if (Mode == "Microphone Noise Gate") Beta4NoiseGate.Threshold = 0.008f;
    }
    private void Finished()
    {
        if (Mode is not "Playlist Editor" and not "Playback Queue" || queue.Count == 0) return;
        advancing = true;
    }
    private void PlayPath(string path)
    {
        int index = SoundboardManager.Sounds.FindIndex(s => s.Path == path);
        if (index < 0) { status = "Queued sound is missing."; return; }
        SoundboardManager.Select(index); SoundboardManager.Play();
    }
    protected override void Tick()
    {
        if (advancing) { advancing = false; if (queue.Count > 0) PlayPath(queue.Dequeue()); }
        var source = SoundManager.PlaybackSource;
        if (source != null && source.GetComponent<Beta4AudioDSP>() == null) source.gameObject.AddComponent<Beta4AudioDSP>();
        if (Mode == "Per-Clip Gain") Beta4AudioDSP.Gain = SoundboardManager.Playing != null && gains.TryGetValue(SoundboardManager.Playing.Path, out float value) ? value : 1f;
        var clip = SoundManager.CurrentClip;
        if (Mode == "A-B Looping" && clip != null && SoundManager.IsPlaying)
        {
            float a = start * clip.length, b = end * clip.length;
            if (b > a + 0.05f && SoundManager.CurrentTime >= b) SoundManager.Seek(a);
        }
        if (Mode == "Fade In Out" && clip != null) Beta4AudioDSP.Envelope = Mathf.Clamp01(Mathf.Min(SoundManager.CurrentTime, clip.length - SoundManager.CurrentTime) / Mathf.Max(0.05f, fade));
        if (Mode == "Crossfade" && previous != null && crossStart >= 0)
        {
            if (!SoundboardManager.IsLoading && SoundManager.IsPlaying)
            {
                if (crossStart == float.MaxValue) crossStart = Time.unscaledTime;
                float t = Mathf.Clamp01((Time.unscaledTime - crossStart) / Mathf.Max(0.1f, fade));
                previous.volume = SoundManager.Volume * (1f - t); Beta4AudioDSP.Envelope = t;
                if (t >= 1f) { previous.Stop(); crossStart = -1f; }
            }
        }
        if (Mode == "Microphone Noise Gate" && Time.unscaledTime >= nextVoice)
        {
            nextVoice = Time.unscaledTime + 1f;
            var voice = GorillaTagger.Instance.myRecorder?.Voice;
            if (voice != null && !gates.TryGetValue(voice, out _))
            {
                var gate = new Beta4NoiseGate();
                if (voice is LocalVoiceAudio<float> f) f.AddPreProcessor((IProcessor<float>)gate);
                else if (voice is LocalVoiceAudio<short> s) s.AddPreProcessor((IProcessor<short>)gate);
                else return;
                gates.Add(voice, gate);
            }
        }
    }
    private void ExportTrim()
    {
        var clip = SoundManager.CurrentClip;
        if (clip == null || clip.loadState != AudioDataLoadState.Loaded || clip.samples > clip.frequency * 600) { status = "Load a readable clip shorter than ten minutes."; return; }
        int first = Mathf.Clamp(Mathf.RoundToInt(start * clip.samples), 0, clip.samples - 1);
        int frames = Mathf.Clamp(Mathf.RoundToInt((end - start) * clip.samples), 1, clip.samples - first);
        float[] samples = new float[frames * clip.channels];
        if (!clip.GetData(samples, first)) { status = "The clip could not be read."; return; }
        string path = Path.Combine(FileManager.SoundFolder, "TrimmedSound-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".wav");
        using var writer = new BinaryWriter(File.Create(path));
        int bytes = samples.Length * 2;
        writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); writer.Write(bytes + 36); writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); writer.Write(16); writer.Write((short)1); writer.Write((short)clip.channels); writer.Write(clip.frequency); writer.Write(clip.frequency * clip.channels * 2); writer.Write((short)(clip.channels * 2)); writer.Write((short)16); writer.Write(System.Text.Encoding.ASCII.GetBytes("data")); writer.Write(bytes);
        foreach (float sample in samples) writer.Write((short)Mathf.RoundToInt(Mathf.Clamp(sample, -1, 1) * 32767));
        writer.Flush(); writer.Dispose(); SoundboardManager.RefreshDownloaded(path); status = "Exported " + path;
    }
    protected override void Window(int id)
    {
        MenuHelper.Label(status);
        if (Mode is "Per-Clip Gain" or "Loudness Normalization" or "Crossfade" or "Fade In Out") MenuHelper.Label("Effects process local playback. Voice mixing keeps its existing microphone volume controls.");
        MenuHelper.Label("Selected: " + SoundboardManager.CurrentName);
        if (MenuHelper.Button("Next Sound")) SoundboardManager.Select(SoundboardManager.SelectedIndex + 1);
        var selected = SoundboardManager.Selected;
        if (Mode == "Sound Favorites")
        {
            if (selected != null && MenuHelper.Button("Toggle Selected Favorite")) { if (!favorites.Add(selected.Path)) favorites.Remove(selected.Path); File.WriteAllText(Path.Combine(FileManager.RootFolder, "SoundFavorites.json"), JsonConvert.SerializeObject(favorites)); }
            foreach (var sound in SoundboardManager.Sounds) if (favorites.Contains(sound.Path) && MenuHelper.Button(sound.Name)) PlayPath(sound.Path);
        }
        if (Mode is "Playlist Editor" or "Playback Queue")
        {
            if (selected != null && playlist.Count < 64 && MenuHelper.Button("Append Selected")) playlist.Add(selected.Path);
            foreach (string item in playlist) MenuHelper.Label(Path.GetFileName(item));
            if (MenuHelper.Button("Play List")) { queue.Clear(); foreach (string item in playlist) queue.Enqueue(item); if (queue.Count > 0) PlayPath(queue.Dequeue()); }
            if (MenuHelper.Button("Clear Queue")) { queue.Clear(); playlist.Clear(); }
            if (Mode == "Playlist Editor")
            {
                string path = Path.Combine(FileManager.RootFolder, "SoundPlaylist.json");
                if (MenuHelper.Button("Save Playlist")) File.WriteAllText(path, JsonConvert.SerializeObject(playlist));
                if (MenuHelper.Button("Load Playlist") && File.Exists(path) && new FileInfo(path).Length < 65536) { playlist.Clear(); playlist.AddRange((JsonConvert.DeserializeObject<string[]>(File.ReadAllText(path)) ?? Array.Empty<string>()).Take(64).Where(p => SoundboardManager.Sounds.Any(s => s.Path == p))); }
            }
        }
        if (Mode is "Clip Trimming" or "A-B Looping")
        {
            start = MenuHelper.Slider(start, 0, 0.99f); end = MenuHelper.Slider(Mathf.Max(start + 0.01f, end), start + 0.01f, 1f);
            MenuHelper.Label($"A {start:P0} â€” B {end:P0}"); if (Mode == "Clip Trimming" && MenuHelper.Button("Export Trimmed WAV Copy")) ExportTrim();
        }
        if (Mode == "Per-Clip Gain")
        {
            gain = MenuHelper.Slider(gain, 0f, 2f); MenuHelper.Label("Clip gain: " + gain.ToString("F2"));
            if (selected != null && MenuHelper.Button("Apply To Selected Clip")) gains[selected.Path] = gain;
        }
        if (Mode is "Crossfade" or "Fade In Out") { fade = MenuHelper.Slider(fade, 0.1f, 5f); MenuHelper.Label("Fade seconds: " + fade.ToString("F1")); }
        if (Mode == "Crossfade" && MenuHelper.Button("Crossfade To Selected") && SoundManager.PlaybackSource is { } source && previous != null && source.clip != null)
        {
            previous.clip = source.clip; previous.time = source.time; previous.volume = SoundManager.Volume; previous.Play(); crossStart = float.MaxValue; SoundboardManager.Play();
        }
        if (Mode == "Loudness Normalization") MenuHelper.Label("Local playback uses a bounded RMS gain with a peak limiter. Voice mixing remains separate.");
        if (Mode == "Microphone Noise Gate") { Beta4NoiseGate.Threshold = MenuHelper.Slider(Beta4NoiseGate.Threshold, 0.001f, 0.05f); MenuHelper.Label("Microphone threshold: " + Beta4NoiseGate.Threshold.ToString("F3")); }
        GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        SoundManager.ClipFinished -= Finished;
        if (Mode == "Per-Clip Gain") Beta4AudioDSP.Gain = 1;
        if (Mode == "Loudness Normalization") Beta4AudioDSP.Normalize = false;
        if (Mode is "Crossfade" or "Fade In Out") Beta4AudioDSP.Envelope = 1;
        if (Mode == "Microphone Noise Gate") Beta4NoiseGate.Threshold = 0;
        base.Cleanup();
    }
    private static readonly string[] Modes = { "Playlist Editor", "Sound Favorites", "Playback Queue", "Crossfade", "Per-Clip Gain", "Loudness Normalization", "Clip Trimming", "Fade In Out", "A-B Looping", "Microphone Noise Gate" };
    [MenuButton("Playlist Editor", ButtonType.Toggle, Category = "Soundboard", Order = 1800, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start0() => Enable<SoundWorkshop>("Playlist Editor");
    [MenuDisable("Playlist Editor")]
    public static void Stop0() => Disable("Playlist Editor");
    [MenuButton("Sound Favorites", ButtonType.Toggle, Category = "Soundboard", Order = 1801, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start1() => Enable<SoundWorkshop>("Sound Favorites");
    [MenuDisable("Sound Favorites")]
    public static void Stop1() => Disable("Sound Favorites");
    [MenuButton("Playback Queue", ButtonType.Toggle, Category = "Soundboard", Order = 1802, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start2() => Enable<SoundWorkshop>("Playback Queue");
    [MenuDisable("Playback Queue")]
    public static void Stop2() => Disable("Playback Queue");
    [MenuButton("Crossfade", ButtonType.Toggle, Category = "Soundboard", Order = 1803, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start3() => Enable<SoundWorkshop>("Crossfade");
    [MenuDisable("Crossfade")]
    public static void Stop3() => Disable("Crossfade");
    [MenuButton("Per-Clip Gain", ButtonType.Toggle, Category = "Soundboard", Order = 1804, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start4() => Enable<SoundWorkshop>("Per-Clip Gain");
    [MenuDisable("Per-Clip Gain")]
    public static void Stop4() => Disable("Per-Clip Gain");
    [MenuButton("Loudness Normalization", ButtonType.Toggle, Category = "Soundboard", Order = 1805, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start5() => Enable<SoundWorkshop>("Loudness Normalization");
    [MenuDisable("Loudness Normalization")]
    public static void Stop5() => Disable("Loudness Normalization");
    [MenuButton("Clip Trimming", ButtonType.Toggle, Category = "Soundboard", Order = 1806, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start6() => Enable<SoundWorkshop>("Clip Trimming");
    [MenuDisable("Clip Trimming")]
    public static void Stop6() => Disable("Clip Trimming");
    [MenuButton("Fade In Out", ButtonType.Toggle, Category = "Soundboard", Order = 1807, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start7() => Enable<SoundWorkshop>("Fade In Out");
    [MenuDisable("Fade In Out")]
    public static void Stop7() => Disable("Fade In Out");
    [MenuButton("A-B Looping", ButtonType.Toggle, Category = "Soundboard", Order = 1808, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start8() => Enable<SoundWorkshop>("A-B Looping");
    [MenuDisable("A-B Looping")]
    public static void Stop8() => Disable("A-B Looping");
    [MenuButton("Microphone Noise Gate", ButtonType.Toggle, Category = "Soundboard", Order = 1809, runOption = RunOption.Once, Description = "Soundboard workshop extension with local exports and bounded audio processing.")]
    public static void Start9() => Enable<SoundWorkshop>("Microphone Noise Gate");
    [MenuDisable("Microphone Noise Gate")]
    public static void Stop9() => Disable("Microphone Noise Gate");
}
internal sealed class Beta4AudioDSP : MonoBehaviour
{
    internal static volatile float Gain = 1f, Envelope = 1f;
    internal static volatile bool Normalize;
    private float normalized = 1f;
    private void OnAudioFilterRead(float[] data, int channels)
    {
        float multiplier = Gain * Envelope;
        if (Normalize)
        {
            double energy = 0; foreach (float sample in data) energy += sample * sample;
            float rms = (float)Math.Sqrt(energy / Math.Max(1, data.Length));
            float desired = rms < 0.001f ? 1f : Math.Min(2f, Beta4Preferences.NormalizationTarget / rms);
            normalized += (desired - normalized) * 0.02f; multiplier *= normalized;
        }
        if (multiplier == 1f && !Normalize) return;
        for (int i = 0; i < data.Length; i++) data[i] = Math.Max(-1f, Math.Min(1f, data[i] * multiplier));
    }
}
internal sealed class Beta4NoiseGate : IProcessor<float>, IProcessor<short>
{
    internal static volatile float Threshold;
    public float[] Process(float[] data)
    {
        float threshold = Threshold; if (threshold <= 0) return data;
        float peak = 0; foreach (float sample in data) peak = Math.Max(peak, Math.Abs(sample));
        if (peak < threshold) Array.Clear(data, 0, data.Length); return data;
    }
    public short[] Process(short[] data)
    {
        float threshold = Threshold; if (threshold <= 0) return data;
        int peak = 0; foreach (short sample in data) peak = Math.Max(peak, Math.Abs((int)sample));
        if (peak < threshold * 32768f) Array.Clear(data, 0, data.Length); return data;
    }
    public void Dispose() { }
}
