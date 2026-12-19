// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Libraries;
using ChudOS.Stuff;
namespace ChudOS.Mods.Expansion;

internal sealed partial class ActivityFeature
{
    static ActivityFeature()
    {
        Activities.Add("Star Field", (Beta4Activities.StarField, Beta4Activities.DisableStarField));
        Activities.Add("Constellation Lines", (Beta4Activities.ConstellationLines, Beta4Activities.DisableConstellationLines));
        Activities.Add("Galaxy Floor", (Beta4Activities.GalaxyFloor, Beta4Activities.DisableGalaxyFloor));
        Activities.Add("Saturn Ring", (Beta4Activities.SaturnRing, Beta4Activities.DisableSaturnRing));
        Activities.Add("Planet Hat", (Beta4Activities.PlanetHat, Beta4Activities.DisablePlanetHat));
        Activities.Add("Halo Crown", (Beta4Activities.HaloCrown, Beta4Activities.DisableHaloCrown));
        Activities.Add("Supernova Pulse", (Beta4Activities.SupernovaBurst, Beta4Activities.DisableSupernovaBurst));
        Activities.Add("Moon Phase Watch", (Beta4Activities.MoonPhaseWatch, Beta4Activities.DisableMoonPhaseWatch));
        Activities.Add("Moonbeam", (Beta4Activities.Moonbeam, Beta4Activities.DisableMoonbeam));
        Activities.Add("Starlight Beacon", (Beta4Activities.StarlightBeacon, Beta4Activities.DisableStarlightBeacon));
        Activities.Add("Wrist Speedometer", (Beta4Activities.Speedometer, Beta4Activities.DisableSpeedometer));
        Activities.Add("Altitude Meter", (Beta4Activities.HeightMeter, Beta4Activities.DisableHeightMeter));
        Activities.Add("Session Timer", (Beta4Activities.SessionTimer, Beta4Activities.DisableSessionTimer));
        Activities.Add("Compass Ring", (Beta4Activities.CompassRing, Beta4Activities.DisableCompassRing));
        Activities.Add("Aurora Ribbons", (Beta4Activities.AuroraRibbons, Beta4Activities.DisableAuroraRibbons));
        Activities.Add("Black Hole Hands", (Beta4Activities.BlackHoleHands, Beta4Activities.DisableBlackHoleHands));
        Activities.Add("Star Aura", (Beta4Activities.StarAura, Beta4Activities.DisableStarAura));
        Activities.Add("Pocket Planet", (Beta4Activities.PocketPlanet, Beta4Activities.DisablePocketPlanet));
        Activities.Add("Pocket Rocket Launcher", (Beta4Activities.RocketLaunch, Beta4Activities.DisableRocketLaunch));
        Activities.Add("Star Catcher", (Beta4Activities.StarCatcher, Beta4Activities.DisableStarCatcher));
        Activities.Add("Space Station", (Beta4Activities.SpaceStation, Beta4Activities.DisableSpaceStation));
        Activities.Add("Satellites", (Beta4Activities.Satellites, Beta4Activities.DisableSatellites));
        Activities.Add("Comet Flyby", (Beta4Activities.CometFlyby, Beta4Activities.DisableCometFlyby));
        Activities.Add("Galaxy Band", (Beta4Activities.GalaxyBand, Beta4Activities.DisableGalaxyBand));
        Activities.Add("Spiral Galaxy", (Beta4Activities.SpiralGalaxy, Beta4Activities.DisableSpiralGalaxy));
        Activities.Add("Pulsar Star", (Beta4Activities.PulsarStar, Beta4Activities.DisablePulsarStar));
        Activities.Add("Starship Fleet", (Beta4Activities.StarshipFleet, Beta4Activities.DisableStarshipFleet));
        Activities.Add("Black Hole Horizon", (Beta4Activities.BlackHoleHorizon, Beta4Activities.DisableBlackHoleHorizon));
        Activities.Add("Space Whale", (Beta4Activities.SpaceWhale, Beta4Activities.DisableSpaceWhale));
        Activities.Add("Battery Meter", (Beta4Activities.BatteryMeter, Beta4Activities.DisableBatteryMeter));
        Activities.Add("Hand Speed Meter", (Beta4Activities.HandSpeed, Beta4Activities.DisableHandSpeed));
        Activities.Add("Microphone Meter", (Beta4Activities.MicMeter, Beta4Activities.DisableMicMeter));
        Activities.Add("Ping Alarm", (Beta4Activities.PingAlarm, Beta4Activities.DisablePingAlarm));
        Activities.Add("Break Reminder", (Beta4Activities.BreakReminder, Beta4Activities.DisableBreakReminder));
        Activities.Add("Countdown Timer", (Beta4Activities.CountdownTimer, Beta4Activities.DisableCountdownTimer));
        Activities.Add("Lap Timer", (Beta4Activities.LapTimer, Beta4Activities.DisableLapTimer));
        Activities.Add("Jump Height Meter", (Beta4Activities.JumpHeight, Beta4Activities.DisableJumpHeight));
        Activities.Add("Air Time Meter", (Beta4Activities.AirTime, Beta4Activities.DisableAirTime));
        Activities.Add("Hand Tap Counter", (Beta4Activities.TapCounter, Beta4Activities.DisableTapCounter));
        Activities.Add("G-Force Meter", (Beta4Activities.GForceMeter, Beta4Activities.DisableGForceMeter));
        Activities.Add("Speed Graph", (Beta4Activities.SpeedGraph, Beta4Activities.DisableSpeedGraph));
        Activities.Add("World Clock", (Beta4Activities.WorldClock, Beta4Activities.DisableWorldClock));
        Activities.Add("Spirit Level", (Beta4Activities.SpiritLevel, Beta4Activities.DisableSpiritLevel));
        Activities.Add("Head Height Meter", (Beta4Activities.HeadHeight, Beta4Activities.DisableHeadHeight));
        Activities.Add("Room Timer", (Beta4Activities.RoomTimer, Beta4Activities.DisableRoomTimer));
        Activities.Add("Mini Solar System", (Beta4Activities.MiniSolarSystem, Beta4Activities.DisableMiniSolarSystem));
        Activities.Add("Planet Builder", (Beta4Activities.PlanetBuilder, Beta4Activities.DisablePlanetBuilder));
        Activities.Add("Star Scope", (Beta4Activities.StarScope, Beta4Activities.DisableStarScope));
        Activities.Add("Snow Globe", (Beta4Activities.SnowGlobe, Beta4Activities.DisableSnowGlobe));
        Activities.Add("Moon Balloon", (Beta4Activities.MoonBalloon, Beta4Activities.DisableMoonBalloon));
        Activities.Add("Spinning Top", (Beta4Activities.SpinningTop, Beta4Activities.DisableSpinningTop));
        Activities.Add("Spirograph", (Beta4Activities.Spirograph, Beta4Activities.DisableSpirograph));
        Activities.Add("Keepy Uppy", (Beta4Activities.KeepyUppy, Beta4Activities.DisableKeepyUppy));
    }
    [MenuButton("Star Field", ButtonType.Toggle, Category = "Visuals", Order = 3000, runOption = RunOption.Once, Description = "Twinkling stars all around you, whatever map you are on. Local only.")]
    public static void FinalActivity0() => Enable<ActivityFeature>("Star Field");
    [MenuDisable("Star Field")]
    public static void StopFinalActivity0() => Disable("Star Field");
    [MenuButton("Constellation Lines", ButtonType.Toggle, Category = "Visuals", Order = 3001, runOption = RunOption.Once, Description = "Your head, hands and body joined up like a constellation. Local only.")]
    public static void FinalActivity1() => Enable<ActivityFeature>("Constellation Lines");
    [MenuDisable("Constellation Lines")]
    public static void StopFinalActivity1() => Disable("Constellation Lines");
    [MenuButton("Galaxy Floor", ButtonType.Toggle, Category = "Visuals", Order = 3002, runOption = RunOption.Once, Description = "A slowly turning spiral galaxy under your feet. Local only.")]
    public static void FinalActivity2() => Enable<ActivityFeature>("Galaxy Floor");
    [MenuDisable("Galaxy Floor")]
    public static void StopFinalActivity2() => Disable("Galaxy Floor");
    [MenuButton("Saturn Ring", ButtonType.Toggle, Category = "Visuals", Order = 3003, runOption = RunOption.Once, Description = "Planetary rings around your body. Local only.")]
    public static void FinalActivity3() => Enable<ActivityFeature>("Saturn Ring");
    [MenuDisable("Saturn Ring")]
    public static void StopFinalActivity3() => Disable("Saturn Ring");
    [MenuButton("Planet Hat", ButtonType.Toggle, Category = "Visuals", Order = 3004, runOption = RunOption.Once, Description = "A tiny ringed planet floating just above your head. Local only.")]
    public static void FinalActivity4() => Enable<ActivityFeature>("Planet Hat");
    [MenuDisable("Planet Hat")]
    public static void StopFinalActivity4() => Disable("Planet Hat");
    [MenuButton("Halo Crown", ButtonType.Toggle, Category = "Visuals", Order = 3005, runOption = RunOption.Once, Description = "A crown of little stars turning above your head. Local only.")]
    public static void FinalActivity5() => Enable<ActivityFeature>("Halo Crown");
    [MenuDisable("Halo Crown")]
    public static void StopFinalActivity5() => Disable("Halo Crown");
    [MenuButton("Supernova Pulse", ButtonType.Toggle, Category = "Visuals", Order = 3006, runOption = RunOption.Once, Description = "Right trigger sets off a supernova from your hand: a shower of sparks and a glowing shockwave. Local only.")]
    public static void FinalActivity6() => Enable<ActivityFeature>("Supernova Pulse");
    [MenuDisable("Supernova Pulse")]
    public static void StopFinalActivity6() => Disable("Supernova Pulse");
    [MenuButton("Moon Phase Watch", ButtonType.Toggle, Category = "Visuals", Order = 3007, runOption = RunOption.Once, Description = "The time and tonight's real moon phase, on your left wrist. Local only.")]
    public static void FinalActivity7() => Enable<ActivityFeature>("Moon Phase Watch");
    [MenuDisable("Moon Phase Watch")]
    public static void StopFinalActivity7() => Disable("Moon Phase Watch");
    [MenuButton("Moonbeam", ButtonType.Toggle, Category = "Visuals", Order = 3008, runOption = RunOption.Once, Description = "A soft beam of moonlight shining from your right hand. Local only.")]
    public static void FinalActivity8() => Enable<ActivityFeature>("Moonbeam");
    [MenuDisable("Moonbeam")]
    public static void StopFinalActivity8() => Disable("Moonbeam");
    [MenuButton("Starlight Beacon", ButtonType.Toggle, Category = "Visuals", Order = 3009, runOption = RunOption.Once, Description = "B drops a beam of starlight wherever your right hand points, to mark a spot. Up to three at once. Local only.")]
    public static void FinalActivity9() => Enable<ActivityFeature>("Starlight Beacon");
    [MenuDisable("Starlight Beacon")]
    public static void StopFinalActivity9() => Disable("Starlight Beacon");
    [MenuButton("Wrist Speedometer", ButtonType.Toggle, Category = "Visuals", Order = 3010, runOption = RunOption.Once, Description = "How fast you are going, and your top speed, on your left wrist. Local only.")]
    public static void FinalActivity10() => Enable<ActivityFeature>("Wrist Speedometer");
    [MenuDisable("Wrist Speedometer")]
    public static void StopFinalActivity10() => Disable("Wrist Speedometer");
    [MenuButton("Altitude Meter", ButtonType.Toggle, Category = "Visuals", Order = 3011, runOption = RunOption.Once, Description = "How high above the ground you are, on your left wrist. Local only.")]
    public static void FinalActivity11() => Enable<ActivityFeature>("Altitude Meter");
    [MenuDisable("Altitude Meter")]
    public static void StopFinalActivity11() => Disable("Altitude Meter");
    [MenuButton("Session Timer", ButtonType.Toggle, Category = "Main", Order = 3012, runOption = RunOption.Once, Description = "How long you have been playing since you turned it on, on your left wrist. Local only.")]
    public static void FinalActivity12() => Enable<ActivityFeature>("Session Timer");
    [MenuDisable("Session Timer")]
    public static void StopFinalActivity12() => Disable("Session Timer");
    [MenuButton("Compass Ring", ButtonType.Toggle, Category = "Visuals", Order = 3013, runOption = RunOption.Once, Description = "A compass ring around your feet that always points north. Local only.")]
    public static void FinalActivity13() => Enable<ActivityFeature>("Compass Ring");
    [MenuDisable("Compass Ring")]
    public static void StopFinalActivity13() => Disable("Compass Ring");
    [MenuButton("Aurora Ribbons", ButtonType.Toggle, Category = "Visuals", Order = 3014, runOption = RunOption.Once, Description = "Ribbons of aurora light flowing from your hands. Local only.")]
    public static void FinalActivity14() => Enable<ActivityFeature>("Aurora Ribbons");
    [MenuDisable("Aurora Ribbons")]
    public static void StopFinalActivity14() => Disable("Aurora Ribbons");
    [MenuButton("Black Hole Hands", ButtonType.Toggle, Category = "Visuals", Order = 3015, runOption = RunOption.Once, Description = "A tiny black hole in each hand, with glowing matter swirling round it. Local only.")]
    public static void FinalActivity15() => Enable<ActivityFeature>("Black Hole Hands");
    [MenuDisable("Black Hole Hands")]
    public static void StopFinalActivity15() => Disable("Black Hole Hands");
    [MenuButton("Star Aura", ButtonType.Toggle, Category = "Visuals", Order = 3016, runOption = RunOption.Once, Description = "Stardust drifting off your body. Local only.")]
    public static void FinalActivity16() => Enable<ActivityFeature>("Star Aura");
    [MenuDisable("Star Aura")]
    public static void StopFinalActivity16() => Disable("Star Aura");
    [MenuButton("Pocket Planet", ButtonType.Toggle, Category = "Holdables", Order = 3017, runOption = RunOption.Once, Description = "A little planet that floats beside you. Grab it with your left grip and throw it; it comes back. Local only.")]
    public static void FinalActivity17() => Enable<ActivityFeature>("Pocket Planet");
    [MenuDisable("Pocket Planet")]
    public static void StopFinalActivity17() => Disable("Pocket Planet");
    [MenuButton("Pocket Rocket Launcher", ButtonType.Toggle, Category = "Fun", Order = 3018, runOption = RunOption.Once, Description = "X launches a little firework rocket from your left hand. Local only.")]
    public static void FinalActivity18() => Enable<ActivityFeature>("Pocket Rocket Launcher");
    [MenuDisable("Pocket Rocket Launcher")]
    public static void StopFinalActivity18() => Disable("Pocket Rocket Launcher");
    [MenuButton("Star Catcher", ButtonType.Toggle, Category = "Fun", Order = 3019, runOption = RunOption.Once, Description = "Stars drift down around you. Touch them with your hands to catch them; your score is on your right wrist. Local only.")]
    public static void FinalActivity19() => Enable<ActivityFeature>("Star Catcher");
    [MenuDisable("Star Catcher")]
    public static void StopFinalActivity19() => Disable("Star Catcher");
    [MenuButton("Space Station", ButtonType.Toggle, Category = "Visuals", Order = 3020, runOption = RunOption.Once, Description = "A small space station with solar-panel wings and blinking lights, slowly orbiting high across your sky. Local only.")]
    public static void FinalActivity20() => Enable<ActivityFeature>("Space Station");
    [MenuDisable("Space Station")]
    public static void StopFinalActivity20() => Disable("Space Station");
    [MenuButton("Satellites", ButtonType.Toggle, Category = "Visuals", Order = 3021, runOption = RunOption.Once, Description = "A few tiny blinking satellites crossing your sky on different paths at different speeds. Local only.")]
    public static void FinalActivity21() => Enable<ActivityFeature>("Satellites");
    [MenuDisable("Satellites")]
    public static void StopFinalActivity21() => Disable("Satellites");
    [MenuButton("Comet Flyby", ButtonType.Toggle, Category = "Visuals", Order = 3022, runOption = RunOption.Once, Description = "Every 40 to 60 seconds a bright comet with a long glowing tail streaks across your sky. Local only.")]
    public static void FinalActivity22() => Enable<ActivityFeature>("Comet Flyby");
    [MenuDisable("Comet Flyby")]
    public static void StopFinalActivity22() => Disable("Comet Flyby");
    [MenuButton("Galaxy Band", ButtonType.Toggle, Category = "Visuals", Order = 3023, runOption = RunOption.Once, Description = "A faint band of the Milky Way arcing across your sky. Local only.")]
    public static void FinalActivity23() => Enable<ActivityFeature>("Galaxy Band");
    [MenuDisable("Galaxy Band")]
    public static void StopFinalActivity23() => Disable("Galaxy Band");
    [MenuButton("Spiral Galaxy", ButtonType.Toggle, Category = "Visuals", Order = 3024, runOption = RunOption.Once, Description = "A large tilted spiral galaxy far off in your sky, with a bright core and glowing arms of stars, turning very slowly. Local only.")]
    public static void FinalActivity24() => Enable<ActivityFeature>("Spiral Galaxy");
    [MenuDisable("Spiral Galaxy")]
    public static void StopFinalActivity24() => Disable("Spiral Galaxy");
    [MenuButton("Pulsar Star", ButtonType.Toggle, Category = "Visuals", Order = 3025, runOption = RunOption.Once, Description = "A small bright star far off in your sky with two beams of light from its poles, sweeping round like a lighthouse. Local only.")]
    public static void FinalActivity25() => Enable<ActivityFeature>("Pulsar Star");
    [MenuDisable("Pulsar Star")]
    public static void StopFinalActivity25() => Disable("Pulsar Star");
    [MenuButton("Starship Fleet", ButtonType.Toggle, Category = "Visuals", Order = 3026, runOption = RunOption.Once, Description = "Every 50 to 80 seconds a small V of sleek ships with glowing engines flies across your sky. Local only.")]
    public static void FinalActivity26() => Enable<ActivityFeature>("Starship Fleet");
    [MenuDisable("Starship Fleet")]
    public static void StopFinalActivity26() => Disable("Starship Fleet");
    [MenuButton("Black Hole Horizon", ButtonType.Toggle, Category = "Visuals", Order = 3027, runOption = RunOption.Once, Description = "A distant black hole hanging in your sky: a dark disc edged with a thin ring of light, with a bright tilted disc of matter swirling round it. Local only.")]
    public static void FinalActivity27() => Enable<ActivityFeature>("Black Hole Horizon");
    [MenuDisable("Black Hole Horizon")]
    public static void StopFinalActivity27() => Disable("Black Hole Horizon");
    [MenuButton("Space Whale", ButtonType.Toggle, Category = "Visuals", Order = 3028, runOption = RunOption.Once, Description = "A huge glowing see-through whale swimming slowly round your sky in a long loop, gently beating its tail. Local only.")]
    public static void FinalActivity28() => Enable<ActivityFeature>("Space Whale");
    [MenuDisable("Space Whale")]
    public static void StopFinalActivity28() => Disable("Space Whale");
    [MenuButton("Battery Meter", ButtonType.Toggle, Category = "Main", Order = 3029, runOption = RunOption.Once, Description = "Your headset's battery and whether it is charging, on your left wrist. Local only.")]
    public static void FinalActivity29() => Enable<ActivityFeature>("Battery Meter");
    [MenuDisable("Battery Meter")]
    public static void StopFinalActivity29() => Disable("Battery Meter");
    [MenuButton("Hand Speed Meter", ButtonType.Toggle, Category = "Movement", Order = 3030, runOption = RunOption.Once, Description = "How fast each of your hands is swinging, and your best this session, in metres a second on your right wrist. Local only.")]
    public static void FinalActivity30() => Enable<ActivityFeature>("Hand Speed Meter");
    [MenuDisable("Hand Speed Meter")]
    public static void StopFinalActivity30() => Disable("Hand Speed Meter");
    [MenuButton("Microphone Meter", ButtonType.Toggle, Category = "Soundboard", Order = 3031, runOption = RunOption.Once, Description = "A little bar above your right wrist showing how loud your own microphone is, so you can check it works. Local only.")]
    public static void FinalActivity31() => Enable<ActivityFeature>("Microphone Meter");
    [MenuDisable("Microphone Meter")]
    public static void StopFinalActivity31() => Disable("Microphone Meter");
    [MenuButton("Ping Alarm", ButtonType.Toggle, Category = "Room", Order = 3032, runOption = RunOption.Once, Description = "A notification when your ping goes over 200 ms, and another once it has settled back down. Local only.")]
    public static void FinalActivity32() => Enable<ActivityFeature>("Ping Alarm");
    [MenuDisable("Ping Alarm")]
    public static void StopFinalActivity32() => Disable("Ping Alarm");
    [MenuButton("Break Reminder", ButtonType.Toggle, Category = "Safety", Order = 3033, runOption = RunOption.Once, Description = "After every half hour of play since you turned it on, a friendly nudge to take a short break. Local only.")]
    public static void FinalActivity33() => Enable<ActivityFeature>("Break Reminder");
    [MenuDisable("Break Reminder")]
    public static void StopFinalActivity33() => Disable("Break Reminder");
    [MenuButton("Countdown Timer", ButtonType.Toggle, Category = "Main", Order = 3034, runOption = RunOption.Once, Description = "X picks 1, 3, 5 or 10 minutes and counts it down on your right wrist, with a notification when time is up. Local only.")]
    public static void FinalActivity34() => Enable<ActivityFeature>("Countdown Timer");
    [MenuDisable("Countdown Timer")]
    public static void StopFinalActivity34() => Disable("Countdown Timer");
    [MenuButton("Lap Timer", ButtonType.Toggle, Category = "Movement", Order = 3035, runOption = RunOption.Once, Description = "A drops a glowing start gate where you stand; going through it starts the clock and every time after records a lap, on your left wrist. Local only.")]
    public static void FinalActivity35() => Enable<ActivityFeature>("Lap Timer");
    [MenuDisable("Lap Timer")]
    public static void StopFinalActivity35() => Disable("Lap Timer");
    [MenuButton("Jump Height Meter", ButtonType.Toggle, Category = "Movement", Order = 3036, runOption = RunOption.Once, Description = "How high your current jump has taken you above where you left the ground, and your best this session, on your left wrist. Local only.")]
    public static void FinalActivity36() => Enable<ActivityFeature>("Jump Height Meter");
    [MenuDisable("Jump Height Meter")]
    public static void StopFinalActivity36() => Disable("Jump Height Meter");
    [MenuButton("Air Time Meter", ButtonType.Toggle, Category = "Movement", Order = 3037, runOption = RunOption.Once, Description = "How long you have been in the air, and your longest time up this session, on your left wrist. Local only.")]
    public static void FinalActivity37() => Enable<ActivityFeature>("Air Time Meter");
    [MenuDisable("Air Time Meter")]
    public static void StopFinalActivity37() => Disable("Air Time Meter");
    [MenuButton("Hand Tap Counter", ButtonType.Toggle, Category = "Movement", Order = 3038, runOption = RunOption.Once, Description = "How many times your hands have tapped a surface this session, and how many in the last minute, on your right wrist. Local only.")]
    public static void FinalActivity38() => Enable<ActivityFeature>("Hand Tap Counter");
    [MenuDisable("Hand Tap Counter")]
    public static void StopFinalActivity38() => Disable("Hand Tap Counter");
    [MenuButton("G-Force Meter", ButtonType.Toggle, Category = "Movement", Order = 3039, runOption = RunOption.Once, Description = "The g-force you are feeling right now, and the highest this session, on your left wrist. Local only.")]
    public static void FinalActivity39() => Enable<ActivityFeature>("G-Force Meter");
    [MenuDisable("G-Force Meter")]
    public static void StopFinalActivity39() => Disable("G-Force Meter");
    [MenuButton("Speed Graph", ButtonType.Toggle, Category = "Movement", Order = 3040, runOption = RunOption.Once, Description = "A small live graph above your right wrist of how fast you have been going over the last ten seconds. Local only.")]
    public static void FinalActivity40() => Enable<ActivityFeature>("Speed Graph");
    [MenuDisable("Speed Graph")]
    public static void StopFinalActivity40() => Disable("Speed Graph");
    [MenuButton("World Clock", ButtonType.Toggle, Category = "Main", Order = 3041, runOption = RunOption.Once, Description = "Your local time, UTC, and the time in New York, London and Tokyo, on your left wrist. Local only.")]
    public static void FinalActivity41() => Enable<ActivityFeature>("World Clock");
    [MenuDisable("World Clock")]
    public static void StopFinalActivity41() => Disable("World Clock");
    [MenuButton("Spirit Level", ButtonType.Toggle, Category = "Holdables", Order = 3042, runOption = RunOption.Once, Description = "A little glass vial lying on your right hand whose bubble shows how level your hand is, with the tilt in degrees. Local only.")]
    public static void FinalActivity42() => Enable<ActivityFeature>("Spirit Level");
    [MenuDisable("Spirit Level")]
    public static void StopFinalActivity42() => Disable("Spirit Level");
    [MenuButton("Head Height Meter", ButtonType.Toggle, Category = "Rig", Order = 3043, runOption = RunOption.Once, Description = "How high your head is above the ground straight below it, and your highest this session, on your left wrist. Local only.")]
    public static void FinalActivity43() => Enable<ActivityFeature>("Head Height Meter");
    [MenuDisable("Head Height Meter")]
    public static void StopFinalActivity43() => Disable("Head Height Meter");
    [MenuButton("Room Timer", ButtonType.Toggle, Category = "Room", Order = 3044, runOption = RunOption.Once, Description = "How long you have been in the room you are in, and your total time in rooms this session, on your right wrist. Local only.")]
    public static void FinalActivity44() => Enable<ActivityFeature>("Room Timer");
    [MenuDisable("Room Timer")]
    public static void StopFinalActivity44() => Disable("Room Timer");
    [MenuButton("Mini Solar System", ButtonType.Toggle, Category = "Holdables", Order = 3045, runOption = RunOption.Once, Description = "A tiny sun with five planets, one of them ringed, circling at different speeds just above your left palm. Local only.")]
    public static void FinalActivity45() => Enable<ActivityFeature>("Mini Solar System");
    [MenuDisable("Mini Solar System")]
    public static void StopFinalActivity45() => Disable("Mini Solar System");
    [MenuButton("Planet Builder", ButtonType.Toggle, Category = "Holdables", Order = 3046, runOption = RunOption.Once, Description = "Hold both grips and pull your hands apart to grow a glowing planet between them; let go and it orbits you, up to three at once. Local only.")]
    public static void FinalActivity46() => Enable<ActivityFeature>("Planet Builder");
    [MenuDisable("Planet Builder")]
    public static void StopFinalActivity46() => Disable("Planet Builder");
    [MenuButton("Star Scope", ButtonType.Toggle, Category = "Holdables", Order = 3047, runOption = RunOption.Once, Description = "Hold your left trigger to raise a little brass telescope whose lens shows a zoomed-in live view of whatever it points at. Local only.")]
    public static void FinalActivity47() => Enable<ActivityFeature>("Star Scope");
    [MenuDisable("Star Scope")]
    public static void StopFinalActivity47() => Disable("Star Scope");
    [MenuButton("Snow Globe", ButtonType.Toggle, Category = "Holdables", Order = 3048, runOption = RunOption.Once, Description = "A snow globe with a tiny ringed planet inside sits on your right hand; shake it to swirl up glittery snow that slowly settles again. Local only.")]
    public static void FinalActivity48() => Enable<ActivityFeature>("Snow Globe");
    [MenuDisable("Snow Globe")]
    public static void StopFinalActivity48() => Disable("Snow Globe");
    [MenuButton("Moon Balloon", ButtonType.Toggle, Category = "Holdables", Order = 3049, runOption = RunOption.Once, Description = "A round glowing moon balloon on a string tied to your left wrist, bobbing along and trailing behind as you move. Local only.")]
    public static void FinalActivity49() => Enable<ActivityFeature>("Moon Balloon");
    [MenuDisable("Moon Balloon")]
    public static void StopFinalActivity49() => Disable("Moon Balloon");
    [MenuButton("Spinning Top", ButtonType.Toggle, Category = "Holdables", Order = 3050, runOption = RunOption.Once, Description = "Press Y to drop a spinning top onto the ground below your right hand; it spins and wanders, wobbles more as it slows, then tips over and fades. Local only.")]
    public static void FinalActivity50() => Enable<ActivityFeature>("Spinning Top");
    [MenuDisable("Spinning Top")]
    public static void StopFinalActivity50() => Disable("Spinning Top");
    [MenuButton("Spirograph", ButtonType.Toggle, Category = "Fun", Order = 3051, runOption = RunOption.Once, Description = "A floating round board beside you where a glowing pen keeps drawing spirograph patterns, each fading away for a new one in different colours. Local only.")]
    public static void FinalActivity51() => Enable<ActivityFeature>("Spirograph");
    [MenuDisable("Spirograph")]
    public static void StopFinalActivity51() => Disable("Spirograph");
    [MenuButton("Keepy Uppy", ButtonType.Toggle, Category = "Fun", Order = 3052, runOption = RunOption.Once, Description = "A light glowing ball drops in front of you; bat it up with your hands to keep it in the air, with your hits in a row and your best floating above it. Local only.")]
    public static void FinalActivity52() => Enable<ActivityFeature>("Keepy Uppy");
    [MenuDisable("Keepy Uppy")]
    public static void StopFinalActivity52() => Disable("Keepy Uppy");
}
