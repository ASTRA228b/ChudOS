// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using ChudOS.Libraries;
using ChudOS.Core.Managers;
using UnityEngine;
using UnityEngine.XR;

namespace ChudOS.Mods.Preview;
internal static class PreviewLimits
{
    internal static readonly HashSet<int> Ignored = new();
    internal static float EffectScale = 1f;
    internal static bool FlashGuard;
    internal static bool Blocked(int actor) => Ignored.Contains(actor);
}

internal sealed partial class GuardPreview : PreviewFeature
{
    private readonly Queue<float> frames = new();
    private readonly float[] samples = new float[256];
    private readonly List<string> captured = new();
    private float next;
    private string import = "";
    private bool requiresControllers, tripped;
    protected override void Setup()
    {
        Open();
        requiresControllers = XRSettings.isDeviceActive;
        if (Mode == "Photosensitivity Guard")
            PreviewLimits.FlashGuard = true;
    }

    protected override void Tick()
    {
        if (Mode == "Frame Spike Capture")
        {
            float frame = Time.unscaledDeltaTime * 1000;
            frames.Enqueue(frame);
            while (frames.Count > 180)
                frames.Dequeue();
            if (frame > 40 + Amount * 160 && Time.time > next)
            {
                next = Time.time + 5;
                captured.Clear();
                captured.AddRange(frames.Select(v => v.ToString("F2", System.Globalization.CultureInfo.InvariantCulture)));
                Status = "Captured " + frames.Count + " frame times; spike " + frame.ToString("F1") + " ms";
            }

            return;
        }

        if (Mode == "Stuck Input Recovery")
        {
            bool stale = MacroManager.IsPlaying && Time.unscaledTime - MacroManager.LastPlaybackApplyAt > 1 + Amount * 3;
            if (stale || !MacroManager.IsPlaying && MacroManager.HasInjectedPose)
            {
                MacroManager.Stop();
                Status = "Released stale ChudOS macro pose state";
            }

            return;
        }

        if (Mode == "Controller Loss Fail-Safe" && XRSettings.isDeviceActive)
            requiresControllers = true;
        if (Mode == "Controller Loss Fail-Safe" && requiresControllers)
        {
            var left = InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
            var right = InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
            bool lost = !XRSettings.isDeviceActive || !left.isValid || !right.isValid;
            if (lost && !tripped)
            {
                tripped = true;
                foreach (var button in ButtonManager.Buttons.ToArray())
                    if (button.Enabled && button.Category == "Movement")
                        ButtonManager.SetEnabled(button, false);
                MacroManager.Stop();
                Status = "Movement stopped: tracked controller unavailable";
            }

            if (!lost)
                tripped = false;
        }

        if (Time.time < next)
            return;
        next = Time.time + .2f;
        if (Mode == "Rolling Audio Level Meter")
        {
            var source = SoundManager.PlaybackSource;
            if (source == null || !source.isPlaying)
            {
                Status = "No local playback signal";
                return;
            }

            source.GetOutputData(samples, 0);
            double sum = 0;
            float peak = 0;
            foreach (float x in samples)
            {
                sum += x * x;
                peak = Mathf.Max(peak, Mathf.Abs(x));
            }

            Status = "Playback peak " + (20 * Math.Log10(Math.Max(1e-6, peak))).ToString("F1") + " dBFS | RMS " + (20 * Math.Log10(Math.Max(1e-6, Math.Sqrt(sum / samples.Length)))).ToString("F1") + " dBFS";
        }

        if (Mode == "Render Budget Guard")
        {
            float target = 1f / Mathf.Lerp(45, 120, Amount);
            if (Time.unscaledDeltaTime > target * 1.2f)
                PreviewLimits.EffectScale = Mathf.Max(.2f, PreviewLimits.EffectScale - .1f);
            else if (Time.unscaledDeltaTime < target * .8f)
                PreviewLimits.EffectScale = Mathf.Min(1, PreviewLimits.EffectScale + .025f);
            Status = "Preview-owned effects budget " + PreviewLimits.EffectScale.ToString("P0");
        }
    }

    protected override void Panel()
    {
        Amount = Slider("Sensitivity", Amount, 0, 1);
        if (Mode == "Replica Quarantine" && Photon.Pun.PhotonNetwork.InRoom)
            foreach (var peer in Photon.Pun.PhotonNetwork.CurrentRoom.Players.Values)
                if (!peer.IsLocal && Button((PreviewLimits.Blocked(peer.ActorNumber) ? "Restore " : "Hide replicas: ") + peer.NickName))
                {
                    if (!PreviewLimits.Ignored.Add(peer.ActorNumber))
                        PreviewLimits.Ignored.Remove(peer.ActorNumber);
                }

        if (Mode == "Frame Spike Capture" && captured.Count > 0 && Button("Export captured timings"))
            File.WriteAllLines(Path.Combine(FileManager.RootFolder, "FrameCapture.csv"), captured);
        if (Mode == "Local Content Import Validator")
        {
            import = GUILayout.TextField(import, 260);
            Text("Local JSON/macro or PCM WAV inspection; no execution.");
            if (Button("Validate file"))
            {
                try
                {
                    var info = new FileInfo(import);
                    if (!info.Exists || info.Length > 8 * 1024 * 1024)
                        throw new FormatException("missing or oversized file");
                    string ext = info.Extension.ToLowerInvariant();
                    if (ext == ".json")
                    {
                        using var file = File.OpenText(info.FullName);
                        using var reader = new Newtonsoft.Json.JsonTextReader(file)
                        {
                            MaxDepth = 16
                        };
                        int tokens = 0;
                        Newtonsoft.Json.JsonToken last = Newtonsoft.Json.JsonToken.None;
                        while (reader.Read())
                        {
                            last = reader.TokenType;
                            if (++tokens > 50000)
                                throw new FormatException("JSON token budget exceeded");
                            if (tokens == 1 && reader.TokenType is not Newtonsoft.Json.JsonToken.StartObject and not Newtonsoft.Json.JsonToken.StartArray)
                                throw new FormatException("expected object or array");
                            if (reader.Value is string text && text.Length > 4096)
                                throw new FormatException("JSON string budget exceeded");
                            if (reader.Value is double number && (double.IsNaN(number) || double.IsInfinity(number)))
                                throw new FormatException("Non-finite JSON number");
                        }

                        if (tokens == 0 || last is not Newtonsoft.Json.JsonToken.EndObject and not Newtonsoft.Json.JsonToken.EndArray || reader.Depth != 0)
                            throw new FormatException("empty or unfinished JSON file");
                        Status = "Bounded JSON parsed; use the target importer's schema validation before use";
                    }
                    else if (ext == ".wav")
                    {
                        using var file = File.OpenRead(info.FullName);
                        Status = WaveCheck.Validate(file);
                    }
                    else if (ext == ".macro")
                    {
                        if (!MacroManager.Valid(MacroManager.ReadRecording(info.FullName)))
                            throw new FormatException("Macro schema rejected");
                        Status = "Bounded compressed macro schema validated";
                    }
                    else
                        throw new FormatException("unsupported format");
                }
                catch (Exception ex)
                {
                    Status = "Rejected: " + ex.Message;
                }
            }
        }

        if (Mode == "Photosensitivity Guard")
            Text("Reduces only this preview's scan / lantern pulses; no medical guarantee.");
        if (Mode == "Stuck Input Recovery")
            Text("Releases stale ChudOS macro pose state if playback stops updating. Hardware input is unchanged.");
    }

    protected override void Cleanup()
    {
        if (Mode == "Replica Quarantine")
            PreviewLimits.Ignored.Clear();
        if (Mode == "Render Budget Guard")
            PreviewLimits.EffectScale = 1;
        if (Mode == "Photosensitivity Guard")
            PreviewLimits.FlashGuard = false;
        base.Cleanup();
    }
}
