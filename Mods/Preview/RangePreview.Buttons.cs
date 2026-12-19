// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class RangePreview
{
    [MenuButton("Projectile Target Painter", ButtonType.Toggle, Category = "Spammers", Order = 4086, runOption = RunOption.Once, Description = "Preview. Author target positions and hit conditions for local projectile practice layouts.")]
    public static void Start86() => Enable<RangePreview>("Projectile Target Painter");
    [MenuDisable("Projectile Target Painter")]
    public static void Stop86() => Disable("Projectile Target Painter");
    [MenuButton("Projectile Ricochet Course", ButtonType.Toggle, Category = "Spammers", Order = 4087, runOption = RunOption.Once, Description = "Preview. Score ordered target hits after required legitimate bounces in a local training course.")]
    public static void Start87() => Enable<RangePreview>("Projectile Ricochet Course");
    [MenuDisable("Projectile Ricochet Course")]
    public static void Stop87() => Disable("Projectile Ricochet Course");
    [MenuButton("Projectile Catch Challenge", ButtonType.Toggle, Category = "Spammers", Order = 4088, runOption = RunOption.Once, Description = "Preview. Catch supported own training projectiles and track timing and streaks.")]
    public static void Start88() => Enable<RangePreview>("Projectile Catch Challenge");
    [MenuDisable("Projectile Catch Challenge")]
    public static void Stop88() => Disable("Projectile Catch Challenge");
    [MenuButton("Projectile Ring Gate Course", ButtonType.Toggle, Category = "Spammers", Order = 4089, runOption = RunOption.Once, Description = "Preview. Time a projectile through an ordered set of authored gates.")]
    public static void Start89() => Enable<RangePreview>("Projectile Ring Gate Course");
    [MenuDisable("Projectile Ring Gate Course")]
    public static void Stop89() => Disable("Projectile Ring Gate Course");
    [MenuButton("Projectile Replay Trails", ButtonType.Toggle, Category = "Spammers", Order = 4090, runOption = RunOption.Once, Description = "Preview. Record and replay cosmetic trajectories of the user's own recent launches.")]
    public static void Start90() => Enable<RangePreview>("Projectile Replay Trails");
    [MenuDisable("Projectile Replay Trails")]
    public static void Stop90() => Disable("Projectile Replay Trails");
    [MenuButton("Projectile Material Gallery", ButtonType.Toggle, Category = "Spammers", Order = 4091, runOption = RunOption.Once, Description = "Preview. Inspect available loaded native projectile visuals with readiness and fallback labels.")]
    public static void Start91() => Enable<RangePreview>("Projectile Material Gallery");
    [MenuDisable("Projectile Material Gallery")]
    public static void Stop91() => Disable("Projectile Material Gallery");
    [MenuButton("Projectile Intercept Trainer", ButtonType.Toggle, Category = "Spammers", Order = 4092, runOption = RunOption.Once, Description = "Preview. Score legitimate launches against bounded moving local practice targets.")]
    public static void Start92() => Enable<RangePreview>("Projectile Intercept Trainer");
    [MenuDisable("Projectile Intercept Trainer")]
    public static void Stop92() => Disable("Projectile Intercept Trainer");
    [MenuButton("Projectile Range Calibrator", ButtonType.Toggle, Category = "Spammers", Order = 4093, runOption = RunOption.Once, Description = "Preview. Compare measured own-projectile flight with the predicted trajectory and show error.")]
    public static void Start93() => Enable<RangePreview>("Projectile Range Calibrator");
    [MenuDisable("Projectile Range Calibrator")]
    public static void Stop93() => Disable("Projectile Range Calibrator");
}
