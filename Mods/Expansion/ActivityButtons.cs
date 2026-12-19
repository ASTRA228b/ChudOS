// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed partial class ActivityFeature : BetaFeature
{
    private (Action Tick, Action Stop) activity;
    private static int active;
    private bool counted;
    internal static readonly Dictionary<string, (Action Tick, Action Stop)> Activities = new(StringComparer.Ordinal)
    {
        ["Magic 8-Ball"] = (Beta4Activities.MagicEightBall, Beta4Activities.DisableMagicEightBall),
        ["Dice Pair"] = (Beta4Activities.SpaceDice, Beta4Activities.DisableSpaceDice),
        ["Glow Sticks"] = (Beta4Activities.GlowSticks, Beta4Activities.DisableGlowSticks),
        ["Kite"] = (Beta4Activities.Kite, Beta4Activities.DisableKite),
        ["Fidget Spinner"] = (Beta4Activities.FidgetSpinner, Beta4Activities.DisableFidgetSpinner),
        ["Slinky"] = (Beta4Activities.Slinky, Beta4Activities.DisableSlinky),
        ["Lava Lamp"] = (Beta4Activities.LavaLamp, Beta4Activities.DisableLavaLamp),
        ["Newtons Cradle"] = (Beta4Activities.NewtonsCradle, Beta4Activities.DisableNewtonsCradle),
        ["Hourglass"] = (Beta4Activities.StarHourglass, Beta4Activities.DisableStarHourglass),
        ["Pinwheel"] = (Beta4Activities.Pinwheel, Beta4Activities.DisablePinwheel),
        ["Asteroid Dodge"] = (Beta4Activities.AsteroidDodge, Beta4Activities.DisableAsteroidDodge),
        ["Comet Squash"] = (Beta4Activities.CometSquash, Beta4Activities.DisableCometSquash),
        ["Target Pop"] = (Beta4Activities.TargetPop, Beta4Activities.DisableTargetPop),
        ["Gravity Golf"] = (Beta4Activities.GravityGolf, Beta4Activities.DisableGravityGolf),
        ["Constellation Connect"] = (Beta4Activities.ConstellationConnect, Beta4Activities.DisableConstellationConnect),
        ["Meteor Defense"] = (Beta4Activities.MeteorDefense, Beta4Activities.DisableMeteorDefense),
        ["Star Footprints"] = (Beta4Activities.StarFootprints, Beta4Activities.DisableStarFootprints),
        ["Orbiting Moons"] = (Beta4Activities.OrbitingMoons, Beta4Activities.DisableOrbitingMoons),
        ["Asteroid Belt"] = (Beta4Activities.AsteroidBelt, Beta4Activities.DisableAsteroidBelt),
        ["Constellation Sky"] = (Beta4Activities.BinaryStars, Beta4Activities.DisableBinaryStars),
        ["Parallax Tunnel"] = (Beta4Activities.WarpSpeed, Beta4Activities.DisableWarpSpeed),
        ["Ping History Graph"] = (Beta4Activities.PingGraph, Beta4Activities.DisablePingGraph),
    };
    protected override void Setup()
    {
        activity = Activities[Mode];
        if (active == 0) { Beta4Activities.ResetToys(); Beta4Activities.ResetArcade(); Beta4Activities.ResetState(); }
        if (Mode == "Session Timer") Beta4Activities.StartSessionTimer();
        if (Mode == "Star Catcher") Beta4Activities.StartStarCatcher();
        if (Mode == "Break Reminder") Beta4Activities.EnableBreakReminder();
        if (Mode == "Countdown Timer") Beta4Activities.EnableCountdownTimer();
        if (Mode == "Lap Timer") Beta4Activities.EnableLapTimer();
        active++; counted = true;
        ChudOS.Mods.Holdables.SharedHoldables.EquipVisual(this, ChudOS.Mods.Settings.ExpansionPreferences.LeftHand ? 0 : 1, Mode, gameObject);
    }
    protected override void Tick()
    {
        Beta4ActivityTools.Owner = transform;
        try { activity.Tick(); } finally { Beta4ActivityTools.Owner = null; }
    }
    protected override void Cleanup()
    {
        ChudOS.Mods.Holdables.SharedHoldables.RemoveOwner(this);
        try { activity.Stop?.Invoke(); }
        finally { if (counted) { counted = false; active--; if (active == 0) Beta4ActivityTools.ReleaseSharedResources(); } }
    }
    [MenuButton("Magic 8-Ball", ButtonType.Toggle, Category = "Holdables", Order = 1000, runOption = RunOption.Once, Controls = "Shake left hand", Description = "Local interactive holdable; Shake left hand.")]
    public static void Activity0() => Enable<ActivityFeature>("Magic 8-Ball");
    [MenuDisable("Magic 8-Ball")]
    public static void StopActivity0() => Disable("Magic 8-Ball");
    [MenuButton("Dice Pair", ButtonType.Toggle, Category = "Holdables", Order = 1001, runOption = RunOption.Once, Controls = "(X)", Description = "Local interactive holdable; (X).")]
    public static void Activity1() => Enable<ActivityFeature>("Dice Pair");
    [MenuDisable("Dice Pair")]
    public static void StopActivity1() => Disable("Dice Pair");
    [MenuButton("Glow Sticks", ButtonType.Toggle, Category = "Holdables", Order = 1002, runOption = RunOption.Once, Controls = "(LG)", Description = "Local interactive holdable; (LG).")]
    public static void Activity2() => Enable<ActivityFeature>("Glow Sticks");
    [MenuDisable("Glow Sticks")]
    public static void StopActivity2() => Disable("Glow Sticks");
    [MenuButton("Kite", ButtonType.Toggle, Category = "Holdables", Order = 1003, runOption = RunOption.Once, Controls = "(RG)", Description = "Local interactive holdable; (RG).")]
    public static void Activity3() => Enable<ActivityFeature>("Kite");
    [MenuDisable("Kite")]
    public static void StopActivity3() => Disable("Kite");
    [MenuButton("Fidget Spinner", ButtonType.Toggle, Category = "Holdables", Order = 1004, runOption = RunOption.Once, Controls = "(RT)", Description = "Local interactive holdable; (RT).")]
    public static void Activity4() => Enable<ActivityFeature>("Fidget Spinner");
    [MenuDisable("Fidget Spinner")]
    public static void StopActivity4() => Disable("Fidget Spinner");
    [MenuButton("Slinky", ButtonType.Toggle, Category = "Holdables", Order = 1005, runOption = RunOption.Once, Controls = "Both hands", Description = "Local interactive holdable; Both hands.")]
    public static void Activity5() => Enable<ActivityFeature>("Slinky");
    [MenuDisable("Slinky")]
    public static void StopActivity5() => Disable("Slinky");
    [MenuButton("Lava Lamp", ButtonType.Toggle, Category = "Holdables", Order = 1006, runOption = RunOption.Once, Controls = "", Description = "Local interactive holdable; no controller button required.")]
    public static void Activity6() => Enable<ActivityFeature>("Lava Lamp");
    [MenuDisable("Lava Lamp")]
    public static void StopActivity6() => Disable("Lava Lamp");
    [MenuButton("Newtons Cradle", ButtonType.Toggle, Category = "Holdables", Order = 1007, runOption = RunOption.Once, Controls = "Hand tap", Description = "Local interactive holdable; Hand tap.")]
    public static void Activity7() => Enable<ActivityFeature>("Newtons Cradle");
    [MenuDisable("Newtons Cradle")]
    public static void StopActivity7() => Disable("Newtons Cradle");
    [MenuButton("Hourglass", ButtonType.Toggle, Category = "Holdables", Order = 1008, runOption = RunOption.Once, Controls = "Turn left hand", Description = "Local interactive holdable; Turn left hand.")]
    public static void Activity8() => Enable<ActivityFeature>("Hourglass");
    [MenuDisable("Hourglass")]
    public static void StopActivity8() => Disable("Hourglass");
    [MenuButton("Pinwheel", ButtonType.Toggle, Category = "Holdables", Order = 1009, runOption = RunOption.Once, Controls = "Move hand", Description = "Local interactive holdable; Move hand.")]
    public static void Activity9() => Enable<ActivityFeature>("Pinwheel");
    [MenuDisable("Pinwheel")]
    public static void StopActivity9() => Disable("Pinwheel");
    [MenuButton("Asteroid Dodge", ButtonType.Toggle, Category = "Fun", Order = 1010, runOption = RunOption.Once, Controls = "Dodge with head", Description = "Local interactive activity; Dodge with head.")]
    public static void Activity10() => Enable<ActivityFeature>("Asteroid Dodge");
    [MenuDisable("Asteroid Dodge")]
    public static void StopActivity10() => Disable("Asteroid Dodge");
    [MenuButton("Comet Squash", ButtonType.Toggle, Category = "Fun", Order = 1011, runOption = RunOption.Once, Controls = "Hit with hands", Description = "Local interactive activity; Hit with hands.")]
    public static void Activity11() => Enable<ActivityFeature>("Comet Squash");
    [MenuDisable("Comet Squash")]
    public static void StopActivity11() => Disable("Comet Squash");
    [MenuButton("Target Pop", ButtonType.Toggle, Category = "Fun", Order = 1012, runOption = RunOption.Once, Controls = "(RT)", Description = "Local interactive activity; (RT).")]
    public static void Activity12() => Enable<ActivityFeature>("Target Pop");
    [MenuDisable("Target Pop")]
    public static void StopActivity12() => Disable("Target Pop");
    [MenuButton("Gravity Golf", ButtonType.Toggle, Category = "Fun", Order = 1013, runOption = RunOption.Once, Controls = "Hand swing", Description = "Local interactive activity; Hand swing.")]
    public static void Activity13() => Enable<ActivityFeature>("Gravity Golf");
    [MenuDisable("Gravity Golf")]
    public static void StopActivity13() => Disable("Gravity Golf");
    [MenuButton("Constellation Connect", ButtonType.Toggle, Category = "Fun", Order = 1014, runOption = RunOption.Once, Controls = "Hand touch", Description = "Local interactive activity; Hand touch.")]
    public static void Activity14() => Enable<ActivityFeature>("Constellation Connect");
    [MenuDisable("Constellation Connect")]
    public static void StopActivity14() => Disable("Constellation Connect");
    [MenuButton("Meteor Defense", ButtonType.Toggle, Category = "Fun", Order = 1015, runOption = RunOption.Once, Controls = "(B)", Description = "Local interactive activity; (B).")]
    public static void Activity15() => Enable<ActivityFeature>("Meteor Defense");
    [MenuDisable("Meteor Defense")]
    public static void StopActivity15() => Disable("Meteor Defense");
    [MenuButton("Star Footprints", ButtonType.Toggle, Category = "Visuals", Order = 1016, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity16() => Enable<ActivityFeature>("Star Footprints");
    [MenuDisable("Star Footprints")]
    public static void StopActivity16() => Disable("Star Footprints");
    [MenuButton("Orbiting Moons", ButtonType.Toggle, Category = "Visuals", Order = 1017, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity17() => Enable<ActivityFeature>("Orbiting Moons");
    [MenuDisable("Orbiting Moons")]
    public static void StopActivity17() => Disable("Orbiting Moons");
    [MenuButton("Asteroid Belt", ButtonType.Toggle, Category = "Visuals", Order = 1018, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity18() => Enable<ActivityFeature>("Asteroid Belt");
    [MenuDisable("Asteroid Belt")]
    public static void StopActivity18() => Disable("Asteroid Belt");
    [MenuButton("Constellation Sky", ButtonType.Toggle, Category = "Visuals", Order = 1019, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity19() => Enable<ActivityFeature>("Constellation Sky");
    [MenuDisable("Constellation Sky")]
    public static void StopActivity19() => Disable("Constellation Sky");
    [MenuButton("Parallax Tunnel", ButtonType.Toggle, Category = "Visuals", Order = 1020, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity20() => Enable<ActivityFeature>("Parallax Tunnel");
    [MenuDisable("Parallax Tunnel")]
    public static void StopActivity20() => Disable("Parallax Tunnel");
    [MenuButton("Ping History Graph", ButtonType.Toggle, Category = "Room", Order = 1021, runOption = RunOption.Once, Controls = "", Description = "Local interactive activity; no controller button required.")]
    public static void Activity21() => Enable<ActivityFeature>("Ping History Graph");
    [MenuDisable("Ping History Graph")]
    public static void StopActivity21() => Disable("Ping History Graph");
}
