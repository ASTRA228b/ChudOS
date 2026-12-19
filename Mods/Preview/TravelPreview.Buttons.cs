// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class TravelPreview
{
    [MenuButton("Hoverboard Cruise Control", ButtonType.Toggle, Category = "Movement", Order = 4001, runOption = RunOption.Once, Description = "Preview. Maintain a selected board speed with bounded acceleration and an immediate brake cancel.")]
    public static void Start1() => Enable<TravelPreview>("Hoverboard Cruise Control");
    [MenuDisable("Hoverboard Cruise Control")]
    public static void Stop1() => Disable("Hoverboard Cruise Control");
    [MenuButton("Hoverboard Drift Assist", ButtonType.Toggle, Category = "Movement", Order = 4002, runOption = RunOption.Once, Description = "Preview. Use a held input to introduce and recover controlled lateral board slip.")]
    public static void Start2() => Enable<TravelPreview>("Hoverboard Drift Assist");
    [MenuDisable("Hoverboard Drift Assist")]
    public static void Stop2() => Disable("Hoverboard Drift Assist");
    [MenuButton("Glider Stall Recovery", ButtonType.Toggle, Category = "Movement", Order = 4003, runOption = RunOption.Once, Description = "Preview. Detect low airspeed and offer bounded recovery assistance when the native glider is ready.")]
    public static void Start3() => Enable<TravelPreview>("Glider Stall Recovery");
    [MenuDisable("Glider Stall Recovery")]
    public static void Stop3() => Disable("Glider Stall Recovery");
    [MenuButton("Pogo Stick", ButtonType.Toggle, Category = "Movement", Order = 4004, runOption = RunOption.Once, Description = "Preview. Compress a held stick against valid ground, store spring energy and steer its release.")]
    public static void Start4() => Enable<TravelPreview>("Pogo Stick");
    [MenuDisable("Pogo Stick")]
    public static void Stop4() => Disable("Pogo Stick");
    [MenuButton("Momentum Redirector", ButtonType.Toggle, Category = "Movement", Order = 4005, runOption = RunOption.Once, Description = "Preview. Steer existing velocity toward a chosen heading while preserving its bounded magnitude.")]
    public static void Start5() => Enable<TravelPreview>("Momentum Redirector");
    [MenuDisable("Momentum Redirector")]
    public static void Stop5() => Disable("Momentum Redirector");
    [MenuButton("Brake Parachute", ButtonType.Toggle, Category = "Movement", Order = 4006, runOption = RunOption.Once, Description = "Preview. Deploy a steerable local canopy model whose simulated drag and lift reduce descent.")]
    public static void Start6() => Enable<TravelPreview>("Brake Parachute");
    [MenuDisable("Brake Parachute")]
    public static void Stop6() => Disable("Brake Parachute");
    [MenuButton("Balance Board Locomotion", ButtonType.Toggle, Category = "Movement", Order = 4007, runOption = RunOption.Once, Description = "Preview. Tilt a held virtual board to control ground acceleration and braking.")]
    public static void Start7() => Enable<TravelPreview>("Balance Board Locomotion");
    [MenuDisable("Balance Board Locomotion")]
    public static void Stop7() => Disable("Balance Board Locomotion");
    [MenuButton("Magnetic Rail Grind", ButtonType.Toggle, Category = "Movement", Order = 4008, runOption = RunOption.Once, Description = "Preview. Place a curved local rail and constrain movement along its tangent with explicit attach and release.")]
    public static void Start8() => Enable<TravelPreview>("Magnetic Rail Grind");
    [MenuDisable("Magnetic Rail Grind")]
    public static void Stop8() => Disable("Magnetic Rail Grind");
    [MenuButton("Slipstream Drafting", ButtonType.Toggle, Category = "Movement", Order = 4009, runOption = RunOption.Once, Description = "Preview. Offer bounded local drafting assistance behind a consenting moving peer.")]
    public static void Start9() => Enable<TravelPreview>("Slipstream Drafting");
    [MenuDisable("Slipstream Drafting")]
    public static void Stop9() => Disable("Slipstream Drafting");
    [MenuButton("Buoyancy Vest", ButtonType.Toggle, Category = "Movement", Order = 4010, runOption = RunOption.Once, Description = "Preview. Trim depth and stabilize the local body only inside confirmed native water volumes.")]
    public static void Start10() => Enable<TravelPreview>("Buoyancy Vest");
    [MenuDisable("Buoyancy Vest")]
    public static void Stop10() => Disable("Buoyancy Vest");
    [MenuButton("Foot Pivot Turning", ButtonType.Toggle, Category = "Movement", Order = 4011, runOption = RunOption.Once, Description = "Preview. Rotate around a user-selected ground pivot while preserving that contact point.")]
    public static void Start11() => Enable<TravelPreview>("Foot Pivot Turning");
    [MenuDisable("Foot Pivot Turning")]
    public static void Stop11() => Disable("Foot Pivot Turning");
    [MenuButton("Collision Rebound Controller", ButtonType.Toggle, Category = "Movement", Order = 4012, runOption = RunOption.Once, Description = "Preview. Reflect local velocity against measured contact normals using held input and a speed budget.")]
    public static void Start12() => Enable<TravelPreview>("Collision Rebound Controller");
    [MenuDisable("Collision Rebound Controller")]
    public static void Stop12() => Disable("Collision Rebound Controller");
}
