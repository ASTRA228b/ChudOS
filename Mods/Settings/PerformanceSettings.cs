// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Stuff;

namespace ChudOS.Mods.Settings;

public static class PerformanceSettings
{
    internal static bool Enabled { get; private set; }

    [MenuButton("Performance Mode", ButtonType.Toggle, Category = "Settings", Order = 864, runOption = RunOption.Once, Description = "Hide the desktop Array List and pause menu gradient animation")]
    public static void Enable() => Enabled = true;

    [MenuDisable("Performance Mode")]
    public static void Disable() => Enabled = false;
}
