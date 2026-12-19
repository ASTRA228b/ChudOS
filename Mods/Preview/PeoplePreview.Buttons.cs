// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class PeoplePreview
{
    [MenuButton("Mute Gun", ButtonType.Toggle, Category = "Player", Order = 4021, runOption = RunOption.Once, Description = "Preview. Point at a player and confirm to toggle only that player's local voice mute.")]
    public static void Start21() => Enable<PeoplePreview>("Mute Gun");
    [MenuDisable("Mute Gun")]
    public static void Stop21() => Disable("Mute Gun");
    [MenuButton("Cosmetic Comparison Board", ButtonType.Toggle, Category = "Player", Order = 4022, runOption = RunOption.Once, Description = "Preview. Compare visible outfit slots on two selected public rigs side by side.")]
    public static void Start22() => Enable<PeoplePreview>("Cosmetic Comparison Board");
    [MenuDisable("Cosmetic Comparison Board")]
    public static void Stop22() => Disable("Cosmetic Comparison Board");
    [MenuButton("Consent-Based High-Five Tracker", ButtonType.Toggle, Category = "Player", Order = 4023, runOption = RunOption.Once, Description = "Preview. Count reciprocal high-fives between opted-in peers with debounce and session reset.")]
    public static void Start23() => Enable<PeoplePreview>("Consent-Based High-Five Tracker");
    [MenuDisable("Consent-Based High-Five Tracker")]
    public static void Stop23() => Disable("Consent-Based High-Five Tracker");
    [MenuButton("Per-Player Voice Equalizer", ButtonType.Toggle, Category = "Player", Order = 4024, runOption = RunOption.Once, Description = "Preview. Apply a reversible local multiband voice filter to a selected peer.")]
    public static void Start24() => Enable<PeoplePreview>("Per-Player Voice Equalizer");
    [MenuDisable("Per-Player Voice Equalizer")]
    public static void Stop24() => Disable("Per-Player Voice Equalizer");
    [MenuButton("Player Motion Signature", ButtonType.Toggle, Category = "Player", Order = 4025, runOption = RunOption.Once, Description = "Preview. Summarize observed cadence and acceleration over a short rolling interval.")]
    public static void Start25() => Enable<PeoplePreview>("Player Motion Signature");
    [MenuDisable("Player Motion Signature")]
    public static void Stop25() => Disable("Player Motion Signature");
    [MenuButton("Player Jump Split Timer", ButtonType.Toggle, Category = "Player", Order = 4026, runOption = RunOption.Once, Description = "Preview. Estimate takeoff, airtime and landing intervals for a selected observed rig.")]
    public static void Start26() => Enable<PeoplePreview>("Player Jump Split Timer");
    [MenuDisable("Player Jump Split Timer")]
    public static void Stop26() => Disable("Player Jump Split Timer");
    [MenuButton("Player Camera Consent Beacon", ButtonType.Toggle, Category = "Player", Order = 4027, runOption = RunOption.Once, Description = "Preview. Let compatible peers announce and revoke voluntary camera consent.")]
    public static void Start27() => Enable<PeoplePreview>("Player Camera Consent Beacon");
    [MenuDisable("Player Camera Consent Beacon")]
    public static void Stop27() => Disable("Player Camera Consent Beacon");
    [MenuButton("Player Relative Scale Preview", ButtonType.Toggle, Category = "Player", Order = 4028, runOption = RunOption.Once, Description = "Preview. Overlay read-only reference silhouettes beside a selected player for visual comparison.")]
    public static void Start28() => Enable<PeoplePreview>("Player Relative Scale Preview");
    [MenuDisable("Player Relative Scale Preview")]
    public static void Stop28() => Disable("Player Relative Scale Preview");
}
