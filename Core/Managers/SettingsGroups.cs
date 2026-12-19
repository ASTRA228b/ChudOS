// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

namespace ChudOS.Core.Managers;

internal static class SettingsGroups
{
    internal const string Root = "Settings";
    private const string Prefix = "Settings/";
    private static readonly Dictionary<string, List<ButtonManager.ButtonData>> Groups = new();
    internal static IReadOnlyList<string> Names { get; private set; } = Array.Empty<string>();

    internal static void Initialize()
    {
        Groups.Clear();
        foreach (var button in ButtonManager.Buttons)
        {
            if (button.Category != Root) continue;
            string group = button.Run.Method.DeclaringType?.Name switch
            {
                "MenuThemes" or "CustomThemeSettings" or "ExpansionPreferences" => "Themes & Fonts",
                "ControllerSettings" => "Input",
                "MenuPositionSettings" or "KeyboardSettings" or "MenuFeedback" => "Menu Controls",
                "JarvisSettings" => "Jarvis",
                "SoundboardTextSettings" or "SoundboardBindings" => "Soundboard",
                "Changetext" or "TranslationManager" => "Boards & Language",
                "MacroSettings" => "Macros",
                "LongArmMods" or "CustomArms" => "Arm Length",
                "PlatformMods" => "Platforms",
                "PullMod" or "SpeedBoostSettings" => "Speed & Pull",
                "WallWalkContact" or "WallWalkV2" => "Wall Walk",
                "NoClipMods" or "TravelMods" or "PortSettings" or "ExtraMovementSettings" or "PredictionSettings" or "GorillaLegs" => "Movement",
                "Beta4Preferences" => "Beta.4 Additions",
                "ExperimentalRoomGuard" => "Network & Privacy",
                "SharedHoldables" or "HoldableCatalogSettings" => "Holdables",
                "ProjectileCatalog" or "ThrowableSpam" or "SharedProjectiles" => "Projectiles",
                "GhostHands" or "PlayerHighlightSettings" or "OverlayMod" or "PitGeoSettings" => "Rig & Visuals",
                "NetworkSafety" or "SafetyMods" or "SharedMenuPresence" or "SharedMenuView" or "TelemetrySettings" or "RoomSession" => "Network & Privacy",
                "MenuProfiles" or "MenuPreferences" or "MenuSettings" or "PerformanceSettings" => "Menu & Profiles",
                _ => "Other Mod Settings"
            };
            string path = Prefix + group;
            if (!Groups.TryGetValue(path, out var buttons)) Groups.Add(path, buttons = new());
            buttons.Add(button);
        }
        Names = Groups.Keys.OrderBy(Name, StringComparer.OrdinalIgnoreCase).ToArray();
    }

    internal static string Name(string path) => path.Substring(Prefix.Length);
    internal static bool IsGroup(string path) => Groups.ContainsKey(path);
    internal static IReadOnlyList<ButtonManager.ButtonData> Buttons(string path) => Groups[path];
}
