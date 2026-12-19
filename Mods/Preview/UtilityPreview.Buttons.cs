// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class UtilityPreview
{
    [MenuButton("Streamer Privacy Mode", ButtonType.Toggle, Category = "Main", Order = 4109, runOption = RunOption.Once, Description = "Preview. Mask selected names and room codes across ChudOS-owned UI and exports.")]
    public static void Start109() => Enable<UtilityPreview>("Streamer Privacy Mode");
    [MenuDisable("Streamer Privacy Mode")]
    public static void Stop109() => Disable("Streamer Privacy Mode");
    [MenuButton("Local Mod Benchmark Runner", ButtonType.Toggle, Category = "Main", Order = 4110, runOption = RunOption.Once, Description = "Preview. Run explicitly selected offline A/B timing captures and restore all touched state.")]
    public static void Start110() => Enable<UtilityPreview>("Local Mod Benchmark Runner");
    [MenuDisable("Local Mod Benchmark Runner")]
    public static void Stop110() => Disable("Local Mod Benchmark Runner");
    [MenuButton("Mod Dependency Graph", ButtonType.Toggle, Category = "Main", Order = 4111, runOption = RunOption.Once, Description = "Preview. Show feature-level shared inputs, assets and state claims with dependency edges.")]
    public static void Start111() => Enable<UtilityPreview>("Mod Dependency Graph");
    [MenuDisable("Mod Dependency Graph")]
    public static void Stop111() => Disable("Mod Dependency Graph");
}
