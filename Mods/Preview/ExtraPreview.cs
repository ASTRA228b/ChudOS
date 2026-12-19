// SPDX-License-Identifier: GPL-3.0-only
using System.IO;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Newtonsoft.Json;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal sealed class ExtraPreview : PreviewFeature
{
    private Transform? pivot, bob;
    private LineRenderer? wire;
    private TextMesh? readout;
    private Vector3 plane;
    private float length = 1, gravity = 9.81f, theta = .7f, omega, elapsed, lastCross, period, nextText;
    private string foreground = "#FFFFFF", background = "#000000";
    private readonly AudioClip? [] clips = new AudioClip? [4];
    private readonly List<AudioClip> generated = new();
    private readonly AudioSource[, ] voices = new AudioSource[4, 2];
    private int[] masks =
    {
        17,
        68,
        85,
        0
    };
    private float bpm = 120, gain = .3f, nextMove;
    private int step, row, column;
    private double nextNote;
    private bool playing, trigger;
    private sealed class Pattern
    {
        public int Version = 1;
        public float Bpm = 120, Gain = .3f;
        public int[] Masks =
        {
            17,
            68,
            85,
            0
        };
    }

    protected override void Setup()
    {
        Open();
        plane = CreativeTools.Head.right;
        if (Mode == "Pendulum Lab")
        {
            pivot = Shape("Pendulum Pivot", PrimitiveType.Sphere, Floor(1.2f) + Vector3.up * 1.8f, Vector3.one * .05f).transform;
            bob = Shape("Pendulum Bob", PrimitiveType.Sphere, pivot.position - Vector3.up, Vector3.one * .12f).transform;
            wire = Line("Pendulum Wire");
        }

        if (Mode == "Color Contrast Checker")
            foreground = "#" + ColorUtility.ToHtmlStringRGB(CreativeTools.Theme);
        if (Mode == "Rhythm Step Sequencer")
        {
            for (int track = 0; track < 4; track++)
            {
                var clip = AudioClip.Create(new[] { "Kick", "Snare", "Hat", "Clap" }[track], 5292, 1, 44100, false);
                var data = new float[5292];
                var random = new System.Random(101 + track);
                float previous = 0;
                for (int i = 0; i < data.Length; i++)
                {
                    float t = i / 44100f, noise = (float)random.NextDouble() * 2 - 1;
                    data[i] = track == 0 ? Mathf.Sin(t * (120 - 75 * t / .12f) * Mathf.PI * 2) * Mathf.Exp(-t * 30) : track == 1 ? noise * Mathf.Exp(-t * 35) : track == 2 ? (noise - previous) * .3f * Mathf.Exp(-t * 75) : noise * Mathf.Exp(-Mathf.Repeat(t, .025f) * 90) * Mathf.Exp(-t * 20);
                    previous = noise;
                    data[i] *= .4f;
                }

                clip.SetData(data, 0);
                clips[track] = clip;
                generated.Add(clip);
                for (int voice = 0; voice < 2; voice++)
                {
                    var obj = new GameObject("ChudOS Sequencer Voice");
                    obj.transform.SetParent(transform, false);
                    Objects.Add(obj);
                    voices[track, voice] = obj.AddComponent<AudioSource>();
                    voices[track, voice].playOnAwake = false;
                }
            }
        }
    }

    protected override void Tick()
    {
        bool vr = UnityEngine.XR.XRSettings.isDeviceActive;
        if (vr && readout == null)
            readout = Label(Mode, CreativeTools.Head.position + Forward * .8f, .013f);
        if (readout != null)
        {
            readout.transform.SetPositionAndRotation(CreativeTools.Head.position + Forward * .8f, CreativeTools.Head.rotation);
        }

        if (vr && !ChudOS.Core.Main.IsMenuOpen)
        {
            var axis = InputLib.LeftJoyStickAxis;
            bool pressed = CreativeTools.Pressed(InputLib.RightTrigger, ref trigger);
            if (Mode == "Pendulum Lab")
            {
                length = Mathf.Clamp(length + axis.y * Time.unscaledDeltaTime * .3f, .3f, 2.5f);
                if (pressed)
                    Release();
            }

            if (Mode == "Color Contrast Checker" && pressed)
            {
                foreground = foreground == "#FFFFFF" ? "#" + ColorUtility.ToHtmlStringRGB(CreativeTools.Theme) : "#FFFFFF";
            }

            if (Mode == "Rhythm Step Sequencer")
            {
                if (axis.sqrMagnitude > .4f && Time.unscaledTime > nextMove)
                {
                    nextMove = Time.unscaledTime + .18f;
                    if (Mathf.Abs(axis.x) > .5f)
                        column = (column + (axis.x > 0 ? 1 : 7)) % 8;
                    if (Mathf.Abs(axis.y) > .5f)
                        row = (row + (axis.y > 0 ? 3 : 1)) % 4;
                }

                if (pressed)
                {
                    if (LG && SoundManager.CurrentClip != null)
                        clips[row] = SoundManager.CurrentClip;
                    else if (RG)
                        TogglePlayback();
                    else
                        masks[row] ^= 1 << column;
                }
            }
        }

        if (Mode == "Rhythm Step Sequencer" && playing)
        {
            double now = AudioSettings.dspTime, interval = 30 / bpm;
            if (nextNote < now - .3)
            {
                nextNote = now + .1;
                step = 0;
            }

            for (int scheduled = 0; scheduled < 2 && nextNote < now + .075; scheduled++)
            {
                int voice = step % 2;
                for (int track = 0; track < 4; track++)
                    if ((masks[track] & (1 << (step % 8))) != 0 && clips[track] != null)
                    {
                        var source = voices[track, voice];
                        source.Stop();
                        source.clip = clips[track];
                        source.volume = gain;
                        source.PlayScheduled(nextNote);
                        source.SetScheduledEndTime(nextNote + Math.Min(.12, clips[track]!.length));
                    }

                nextNote += interval;
                step = (step + 1) % 16;
            }
        }

        if (Time.unscaledTime < nextText)
            return;
        nextText = Time.unscaledTime + .15f;
        if (Mode == "Pendulum Lab")
            Status = "Period: " + (period > 0 ? period.ToString("F2") + "s" : "measuring") + " | Small-angle model: " + (Mathf.PI * 2 * Mathf.Sqrt(length / gravity)).ToString("F2") + "s";
        if (Mode == "Color Contrast Checker")
        {
            if (ColorUtility.TryParseHtmlString(foreground, out var a) && ColorUtility.TryParseHtmlString(background, out var b))
            {
                b = new Color(b.r * b.a, b.g * b.a, b.b * b.a);
                a = new Color(a.r * a.a + b.r * (1 - a.a), a.g * a.a + b.g * (1 - a.a), a.b * a.a + b.b * (1 - a.a));
                Status = "Relative luminance contrast: " + ContrastMath.Ratio(a.r, a.g, a.b, b.r, b.g, b.b).ToString("F2") + ":1";
            }
            else
                Status = "Enter valid hex colors";
        }

        if (Mode == "Rhythm Step Sequencer")
            Status = (playing ? "Playing" : "Stopped") + " | " + bpm.ToString("F0") + " BPM | Step " + (step % 8 + 1) + " | Cursor " + (row + 1) + "," + (column + 1);
        if (readout != null)
        {
            var text = new System.Text.StringBuilder(Mode + "\n" + Status);
            if (Mode == "Rhythm Step Sequencer")
            {
                text.Append("\nStick: cursor | RT: toggle\nRG+RT: play | LG+RT: assign current clip\n");
                for (int t = 0; t < 4; t++)
                {
                    for (int s = 0; s < 8; s++)
                        text.Append(t == row && s == column ? ((masks[t] & (1 << s)) != 0 ? "[X]" : "[.]") : (masks[t] & (1 << s)) != 0 ? " X " : " . ");
                    text.AppendLine();
                }
            }
            else if (Mode == "Pendulum Lab")
                text.Append("\nLeft stick: length | RT: release");
            else
                text.Append("\nRT: compare white / theme color");
            readout.text = text.ToString();
        }
    }

    protected override void PhysicsTick()
    {
        if (Mode != "Pendulum Lab" || pivot == null || bob == null || wire == null)
            return;
        float dt = Mathf.Min(.04f, Time.fixedDeltaTime), old = theta;
        elapsed += dt;
        omega += (-gravity / length * Mathf.Sin(theta) - omega * .025f) * dt;
        theta += omega * dt;
        if (old > 0 && theta <= 0)
        {
            if (lastCross > 0)
                period = elapsed - lastCross;
            lastCross = elapsed;
        }

        bob.position = pivot.position + (plane * Mathf.Sin(theta) - Vector3.up * Mathf.Cos(theta)) * length;
        wire.SetPosition(0, pivot.position);
        wire.SetPosition(1, bob.position);
    }

    private void Release()
    {
        theta = .7f;
        omega = elapsed = lastCross = period = 0;
    }

    private void TogglePlayback()
    {
        playing = !playing;
        step = 0;
        nextNote = AudioSettings.dspTime + .1;
        if (!playing)
            foreach (var source in voices)
                source.Stop();
    }

    protected override void Panel()
    {
        if (Mode == "Pendulum Lab")
        {
            length = Slider("Length (m)", length, .3f, 2.5f);
            gravity = Slider("Model gravity", gravity, 1, 20);
            if (Button("Release pendulum"))
                Release();
            Text("Local numerical pendulum model; measured period compared with the small-angle approximation.");
        }

        if (Mode == "Color Contrast Checker")
        {
            foreground = GUILayout.TextField(foreground, 9);
            background = GUILayout.TextField(background, 9);
            if (Button("Use current theme foreground"))
                foreground = "#" + ColorUtility.ToHtmlStringRGB(CreativeTools.Theme);
            if (Button("Copy color pair and ratio"))
                GUIUtility.systemCopyBuffer = foreground + " / " + background + " | " + Status;
            Text("Alpha is composited against the chosen background, over black. This readout does not change your theme.");
        }

        if (Mode == "Rhythm Step Sequencer")
        {
            bpm = Slider("BPM", bpm, 40, 200);
            gain = Slider("Local gain", gain, 0, .5f);
            if (Button(playing ? "Stop sequencer" : "Play sequencer"))
                TogglePlayback();
            for (int track = 0; track < 4; track++)
            {
                Text(clips[track] != null ? clips[track]!.name : "Empty track");
                GUILayout.BeginHorizontal();
                for (int s = 0; s < 8; s++)
                    if (ChudOS.Core.AGUI.GUIHelpers.MenuHelper.Button((masks[track] & (1 << s)) != 0 ? "X" : ".", GUILayout.Width(36)))
                        masks[track] ^= 1 << s;
                GUILayout.EndHorizontal();
                if (Button("Assign current clip to track " + (track + 1)) && SoundManager.CurrentClip != null)
                    clips[track] = SoundManager.CurrentClip;
            }

            Text("Eight eighth-note steps; generated percussion included. Uses the first 120ms of assigned clips. Local only.");
            string path = Path.Combine(FileManager.RootFolder, "RhythmPattern.json");
            if (Button("Save timing pattern"))
            {
                Directory.CreateDirectory(FileManager.RootFolder);
                File.WriteAllText(path, JsonConvert.SerializeObject(new Pattern { Bpm = bpm, Gain = gain, Masks = masks }));
            }

            if (Button("Load timing pattern"))
            {
                try
                {
                    if (!File.Exists(path) || new FileInfo(path).Length > 4096)
                        throw new FormatException();
                    var data = JsonConvert.DeserializeObject<Pattern>(File.ReadAllText(path), new JsonSerializerSettings { MaxDepth = 4, TypeNameHandling = TypeNameHandling.None });
                    if (data == null || data.Version != 1 || !CreativeTools.Finite(data.Bpm) || data.Bpm is < 40 or > 200 || !CreativeTools.Finite(data.Gain) || data.Gain is < 0 or > .5f || data.Masks == null || data.Masks.Length != 4 || data.Masks.Any(m => m is < 0 or > 255))
                        throw new FormatException();
                    bpm = data.Bpm;
                    gain = data.Gain;
                    masks = data.Masks;
                }
                catch (Exception)
                {
                    Status = "Pattern rejected or unavailable";
                }
            }
        }
    }

    protected override void Cleanup()
    {
        foreach (var source in voices)
            if (source != null)
                source.Stop();
        foreach (var clip in generated)
            if (clip != null)
                Destroy(clip);
        base.Cleanup();
    }

    [MenuButton("Pendulum Lab", ButtonType.Toggle, Category = "Fun", Order = 4600, runOption = RunOption.Once, Description = "Interactive local pendulum model with adjustable length, gravity and measured period.")]
    public static void StartPendulum() => Enable<ExtraPreview>("Pendulum Lab");
    [MenuDisable("Pendulum Lab")]
    public static void StopPendulum() => Disable("Pendulum Lab");
    [MenuButton("Color Contrast Checker", ButtonType.Toggle, Category = "Main", Order = 4601, runOption = RunOption.Once, Description = "Compare two sRGB colors using their relative luminance contrast, without changing the theme.")]
    public static void StartContrast() => Enable<ExtraPreview>("Color Contrast Checker");
    [MenuDisable("Color Contrast Checker")]
    public static void StopContrast() => Disable("Color Contrast Checker");
    [MenuButton("Rhythm Step Sequencer", ButtonType.Toggle, Category = "Soundboard", Order = 4602, runOption = RunOption.Once, Description = "Program, save and play an eight-step four-track local percussion pattern with DSP-clock scheduling.")]
    public static void StartSequencer() => Enable<ExtraPreview>("Rhythm Step Sequencer");
    [MenuDisable("Rhythm Step Sequencer")]
    public static void StopSequencer() => Disable("Rhythm Step Sequencer");
}
