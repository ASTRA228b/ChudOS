// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class TablePreview
{
    [MenuButton("Frisbee Golf", ButtonType.Toggle, Category = "Fun", Order = 4041, runOption = RunOption.Once, Description = "Preview. Play authored local disc courses with aerodynamic flight and throw counting.")]
    public static void Start41() => Enable<TablePreview>("Frisbee Golf");
    [MenuDisable("Frisbee Golf")]
    public static void Stop41() => Disable("Frisbee Golf");
    [MenuButton("Foosball", ButtonType.Toggle, Category = "Fun", Order = 4042, runOption = RunOption.Once, Description = "Preview. Control constrained table rods, ball collisions and goals.")]
    public static void Start42() => Enable<TablePreview>("Foosball");
    [MenuDisable("Foosball")]
    public static void Stop42() => Disable("Foosball");
    [MenuButton("Puck Curling", ButtonType.Toggle, Category = "Fun", Order = 4043, runOption = RunOption.Once, Description = "Preview. Launch stones, sweep to alter bounded friction and score ends around a target.")]
    public static void Start43() => Enable<TablePreview>("Puck Curling");
    [MenuDisable("Puck Curling")]
    public static void Stop43() => Disable("Puck Curling");
    [MenuButton("Mini Tower Defense", ButtonType.Toggle, Category = "Fun", Order = 4055, runOption = RunOption.Once, Description = "Preview. Place local turrets along a ground path and resolve bounded enemy waves.")]
    public static void Start55() => Enable<TablePreview>("Mini Tower Defense");
    [MenuDisable("Mini Tower Defense")]
    public static void Stop55() => Disable("Mini Tower Defense");
}
