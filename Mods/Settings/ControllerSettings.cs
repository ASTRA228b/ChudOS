// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using ChudOS.Core.Managers;
using ChudOS.Stuff;
using UnityEngine;

namespace ChudOS.Mods.Settings;

public static class ControllerSettings
{
    private static string SavePath => Path.Combine(FileManager.RootFolder, "wand-input.txt");
    internal static void Initialize()
    {
        bool enabled = false;
        try { enabled = File.Exists(SavePath) && new FileInfo(SavePath).Length <= 16 && File.ReadAllText(SavePath).Trim() == "1"; }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.LogWarning("[ChudOS] Could not read Wand settings."); }
        ButtonManager.SetEnabled("HTC Wand Mode", enabled);
        AstraCompanions.WandButtons.Set("ChudOS", enabled);
    }
    private static void Set(bool enabled)
    {
        AstraCompanions.WandButtons.Set("ChudOS", enabled);
        try
        {
            Directory.CreateDirectory(FileManager.RootFolder);
            string temp = SavePath + ".tmp"; File.WriteAllText(temp, enabled ? "1" : "0");
            if (File.Exists(SavePath)) File.Replace(temp, SavePath, null); else File.Move(temp, SavePath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { Debug.LogWarning("[ChudOS] Could not save Wand settings."); }
    }
    [MenuButton("HTC Wand Mode", ButtonType.Toggle, Category = "Settings", Order = 239, runOption = RunOption.Once, Notify = false, Description = "Left face opens ChudOS; right face opens ChudPad. Saves automatically. Enable in either companion.")]
    public static void Enable() => Set(true);
    [MenuDisable("HTC Wand Mode")]
    public static void Disable() => Set(false);
}
