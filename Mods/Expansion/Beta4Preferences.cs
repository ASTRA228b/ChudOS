// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using ChudOS.Stuff;
namespace ChudOS.Mods.Expansion;
internal static class Beta4Preferences
{
    internal static float GadgetPower = 1.25f;
    [MenuButton("Gadget Default Power", ButtonType.Option, Category = "Settings", Order = 1900, Options = new[] { "1.25x", "1.5x", "2x" }, Notify = false)]
    public static void Set0() => GadgetPower = new float[] { 1.25f, 1.5f, 2f }[ButtonManager.GetButton("Gadget Default Power")!.OptionIndex];
    internal static float BuilderInterval = 0.25f;
    [MenuButton("Builder Emission Interval", ButtonType.Option, Category = "Settings", Order = 1901, Options = new[] { "0.25s", "0.5s", "1s" }, Notify = false)]
    public static void Set1() => BuilderInterval = new float[] { 0.25f, 0.5f, 1f }[ButtonManager.GetButton("Builder Emission Interval")!.OptionIndex];
    internal static float PreviewSpin = 25f;
    [MenuButton("Holdable Preview Spin", ButtonType.Option, Category = "Settings", Order = 1902, Options = new[] { "Normal", "Slow", "Off" }, Notify = false)]
    public static void Set2() => PreviewSpin = new float[] { 25f, 10f, 0f }[ButtonManager.GetButton("Holdable Preview Spin")!.OptionIndex];
    internal static int ObjectBudget = 256;
    [MenuButton("Activity Object Budget", ButtonType.Option, Category = "Settings", Order = 1903, Options = new[] { "256", "128", "512" }, Notify = false)]
    public static void Set3() => ObjectBudget = new int[] { 256, 128, 512 }[ButtonManager.GetButton("Activity Object Budget")!.OptionIndex];
    internal static volatile float NormalizationTarget = 0.15f;
    [MenuButton("Sound Normalization Target", ButtonType.Option, Category = "Settings", Order = 1904, Options = new[] { "0.15", "0.10", "0.20" }, Notify = false)]
    public static void Set4() => NormalizationTarget = new float[] { 0.15f, 0.1f, 0.2f }[ButtonManager.GetButton("Sound Normalization Target")!.OptionIndex];
    internal static float MacroCameraInterval = 0.125f;
    [MenuButton("Macro Camera Rate", ButtonType.Option, Category = "Settings", Order = 1905, Options = new[] { "8 FPS", "4 FPS", "2 FPS" }, Notify = false)]
    public static void Set5() => MacroCameraInterval = new float[] { 0.125f, 0.25f, 0.5f }[ButtonManager.GetButton("Macro Camera Rate")!.OptionIndex];
    internal static float PlayerInterval = 0.25f;
    [MenuButton("Player Study Sample Rate", ButtonType.Option, Category = "Settings", Order = 1906, Options = new[] { "4 Hz", "2 Hz", "10 Hz" }, Notify = false)]
    public static void Set6() => PlayerInterval = new float[] { 0.25f, 0.5f, 0.1f }[ButtonManager.GetButton("Player Study Sample Rate")!.OptionIndex];
    internal static float DiagnosticInterval = 0.5f;
    [MenuButton("Diagnostic Refresh Rate", ButtonType.Option, Category = "Settings", Order = 1907, Options = new[] { "2 Hz", "1 Hz", "4 Hz" }, Notify = false)]
    public static void Set7() => DiagnosticInterval = new float[] { 0.5f, 1f, 0.25f }[ButtonManager.GetButton("Diagnostic Refresh Rate")!.OptionIndex];
    internal static int WheelSlots = 8;
    [MenuButton("Quick Wheel Slots", ButtonType.Option, Category = "Settings", Order = 1908, Options = new[] { "8", "6", "4" }, Notify = false)]
    public static void Set8() => WheelSlots = new int[] { 8, 6, 4 }[ButtonManager.GetButton("Quick Wheel Slots")!.OptionIndex];
    internal static int StressLimit = 64;
    [MenuButton("Local Stress Object Limit", ButtonType.Option, Category = "Settings", Order = 1909, Options = new[] { "64", "32", "128" }, Notify = false)]
    public static void Set9() => StressLimit = new int[] { 64, 32, 128 }[ButtonManager.GetButton("Local Stress Object Limit")!.OptionIndex];
}
