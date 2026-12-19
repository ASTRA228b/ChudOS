// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.SoundBoard;

internal sealed class PlaybackEffects : ExpansionWindowFeature
{
    private Behaviour? effect;
    private float amount = .4f;
    protected override void Setup()
    {
        SoundManager.Init();
        var source = SoundManager.PlaybackSource;
        if (source == null) { Unavailable("Soundboard playback is unavailable."); return; }
        OpenWindow(894400 + Array.IndexOf(Modes, Mode), Mode);
        Type type = Mode switch
        {
            "Playback Reverb" => typeof(AudioReverbFilter), "Playback Echo" => typeof(AudioEchoFilter),
            "Playback Chorus" => typeof(AudioChorusFilter), "Playback Low Pass" => typeof(AudioLowPassFilter),
            "Playback High Pass" => typeof(AudioHighPassFilter), _ => typeof(AudioDistortionFilter)
        };
        if (source.GetComponent(type) != null) { Unavailable("Another effect already owns this filter."); return; }
        effect = (Behaviour)source.gameObject.AddComponent(type);
        Apply();
    }
    private void Apply()
    {
        if (effect is AudioReverbFilter reverb) { reverb.reverbPreset = AudioReverbPreset.User; reverb.dryLevel = 0; reverb.room = -1000; reverb.reverbLevel = Mathf.Lerp(-3000, 0, amount); reverb.decayTime = Mathf.Lerp(.2f, 3f, amount); }
        if (effect is AudioEchoFilter echo) { echo.delay = Mathf.Lerp(50, 500, amount); echo.decayRatio = .3f; echo.wetMix = amount * .5f; echo.dryMix = 1f; }
        if (effect is AudioChorusFilter chorus) { chorus.dryMix = .8f; chorus.wetMix1 = amount; chorus.wetMix2 = chorus.wetMix3 = amount * .4f; chorus.rate = 1f; chorus.depth = amount; }
        if (effect is AudioLowPassFilter low) low.cutoffFrequency = Mathf.Lerp(18000, 500, amount);
        if (effect is AudioHighPassFilter high) high.cutoffFrequency = Mathf.Lerp(50, 4000, amount);
        if (effect is AudioDistortionFilter distortion) distortion.distortionLevel = amount * .6f;
    }
    protected override void Tick() { if (effect == null) Unavailable("The soundboard playback source was removed."); }
    protected override void Window(int id)
    {
        MenuHelper.Label("Local soundboard playback only; microphone output is unchanged.");
        MenuHelper.Label("Amount: " + amount.ToString("P0"));
        float value = MenuHelper.Slider(amount, 0f, 1f);
        if (value != amount) { amount = value; Apply(); }
        GUI.DragWindow();
    }
    protected override void Cleanup() { if (effect != null) { effect.enabled = false; Destroy(effect); } base.Cleanup(); }
    private static readonly string[] Modes = { "Playback Reverb", "Playback Echo", "Playback Chorus", "Playback Low Pass", "Playback High Pass", "Playback Distortion" };
    [MenuButton("Playback Reverb", ButtonType.Toggle, Category = "Soundboard", Order = 3600, runOption = RunOption.Once, Description = "Adjustable reverb for local soundboard playback.")]
    public static void StartReverb() => Enable<PlaybackEffects>("Playback Reverb");
    [MenuDisable("Playback Reverb")] public static void StopReverb() => Disable("Playback Reverb");
    [MenuButton("Playback Echo", ButtonType.Toggle, Category = "Soundboard", Order = 3601, runOption = RunOption.Once, Description = "Adjustable echo for local soundboard playback.")]
    public static void StartEcho() => Enable<PlaybackEffects>("Playback Echo");
    [MenuDisable("Playback Echo")] public static void StopEcho() => Disable("Playback Echo");
    [MenuButton("Playback Chorus", ButtonType.Toggle, Category = "Soundboard", Order = 3602, runOption = RunOption.Once, Description = "Adjustable chorus for local soundboard playback.")]
    public static void StartChorus() => Enable<PlaybackEffects>("Playback Chorus");
    [MenuDisable("Playback Chorus")] public static void StopChorus() => Disable("Playback Chorus");
    [MenuButton("Playback Low Pass", ButtonType.Toggle, Category = "Soundboard", Order = 3603, runOption = RunOption.Once, Description = "Adjustable high-frequency filtering for local playback.")]
    public static void StartLow() => Enable<PlaybackEffects>("Playback Low Pass");
    [MenuDisable("Playback Low Pass")] public static void StopLow() => Disable("Playback Low Pass");
    [MenuButton("Playback High Pass", ButtonType.Toggle, Category = "Soundboard", Order = 3604, runOption = RunOption.Once, Description = "Adjustable low-frequency filtering for local playback.")]
    public static void StartHigh() => Enable<PlaybackEffects>("Playback High Pass");
    [MenuDisable("Playback High Pass")] public static void StopHigh() => Disable("Playback High Pass");
    [MenuButton("Playback Distortion", ButtonType.Toggle, Category = "Soundboard", Order = 3605, runOption = RunOption.Once, Description = "Bounded distortion for local soundboard playback.")]
    public static void StartDistortion() => Enable<PlaybackEffects>("Playback Distortion");
    [MenuDisable("Playback Distortion")] public static void StopDistortion() => Disable("Playback Distortion");
}
