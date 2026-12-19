// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class AudioPreview
{
    [MenuButton("Playback Equalizer", ButtonType.Toggle, Category = "Soundboard", Order = 4094, runOption = RunOption.Once, Description = "Preview. Apply real multiband biquad processing to ChudOS playback with reversible bypass.")]
    public static void Start94() => Enable<AudioPreview>("Playback Equalizer");
    [MenuDisable("Playback Equalizer")]
    public static void Stop94() => Disable("Playback Equalizer");
    [MenuButton("Playback Compressor", ButtonType.Toggle, Category = "Soundboard", Order = 4095, runOption = RunOption.Once, Description = "Preview. Apply bounded attack, release, ratio and threshold dynamics to playback.")]
    public static void Start95() => Enable<AudioPreview>("Playback Compressor");
    [MenuDisable("Playback Compressor")]
    public static void Stop95() => Disable("Playback Compressor");
    [MenuButton("Speech Ducking", ButtonType.Toggle, Category = "Soundboard", Order = 4096, runOption = RunOption.Once, Description = "Preview. Lower ChudOS playback while supported local voice activity is present and restore gain smoothly.")]
    public static void Start96() => Enable<AudioPreview>("Speech Ducking");
    [MenuDisable("Speech Ducking")]
    public static void Stop96() => Disable("Speech Ducking");
    [MenuButton("Beat-Synced Sample Pads", ButtonType.Toggle, Category = "Soundboard", Order = 4097, runOption = RunOption.Once, Description = "Preview. Trigger bounded polyphonic samples on a quantized local beat clock.")]
    public static void Start97() => Enable<AudioPreview>("Beat-Synced Sample Pads");
    [MenuDisable("Beat-Synced Sample Pads")]
    public static void Stop97() => Disable("Beat-Synced Sample Pads");
    [MenuButton("Audio Cue Sheet", ButtonType.Toggle, Category = "Soundboard", Order = 4098, runOption = RunOption.Once, Description = "Preview. Associate local playback clips with operator text cues and progress through a show list.")]
    public static void Start98() => Enable<AudioPreview>("Audio Cue Sheet");
    [MenuDisable("Audio Cue Sheet")]
    public static void Stop98() => Disable("Audio Cue Sheet");
}
