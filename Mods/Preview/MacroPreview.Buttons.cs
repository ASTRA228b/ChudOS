// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class MacroPreview
{
    [MenuButton("Branching Macro Routes", ButtonType.Toggle, Category = "Macros", Order = 4099, runOption = RunOption.Once, Description = "Preview. Choose among explicit recorded branches at authored decision points.")]
    public static void Start99() => Enable<MacroPreview>("Branching Macro Routes");
    [MenuDisable("Branching Macro Routes")]
    public static void Stop99() => Disable("Branching Macro Routes");
    [MenuButton("Conditional Macro Triggers", ButtonType.Toggle, Category = "Macros", Order = 4100, runOption = RunOption.Once, Description = "Preview. Start an approved local macro when allowlisted local conditions match and cooldown permits.")]
    public static void Start100() => Enable<MacroPreview>("Conditional Macro Triggers");
    [MenuDisable("Conditional Macro Triggers")]
    public static void Stop100() => Disable("Conditional Macro Triggers");
    [MenuButton("Macro Dry Run", ButtonType.Toggle, Category = "Macros", Order = 4101, runOption = RunOption.Once, Description = "Preview. Simulate sampled route bounds and collisions without moving the player.")]
    public static void Start101() => Enable<MacroPreview>("Macro Dry Run");
    [MenuDisable("Macro Dry Run")]
    public static void Stop101() => Disable("Macro Dry Run");
    [MenuButton("Macro Step Debugger", ButtonType.Toggle, Category = "Macros", Order = 4102, runOption = RunOption.Once, Description = "Preview. Inspect a ghost recording frame by frame with channel values and events.")]
    public static void Start102() => Enable<MacroPreview>("Macro Step Debugger");
    [MenuDisable("Macro Step Debugger")]
    public static void Stop102() => Disable("Macro Step Debugger");
    [MenuButton("Macro Segment Retiming", ButtonType.Toggle, Category = "Macros", Order = 4103, runOption = RunOption.Once, Description = "Preview. Change timestamps inside a selected interval while preserving boundary continuity.")]
    public static void Start103() => Enable<MacroPreview>("Macro Segment Retiming");
    [MenuDisable("Macro Segment Retiming")]
    public static void Stop103() => Disable("Macro Segment Retiming");
    [MenuButton("Macro Path Simplifier", ButtonType.Toggle, Category = "Macros", Order = 4104, runOption = RunOption.Once, Description = "Preview. Reduce redundant samples within user-set position and rotation error bounds.")]
    public static void Start104() => Enable<MacroPreview>("Macro Path Simplifier");
    [MenuDisable("Macro Path Simplifier")]
    public static void Stop104() => Disable("Macro Path Simplifier");
    [MenuButton("Macro Spatial Retargeter", ButtonType.Toggle, Category = "Macros", Order = 4105, runOption = RunOption.Once, Description = "Preview. Transform a copy around a chosen anchor with rotation, bounded scale and ground alignment.")]
    public static void Start105() => Enable<MacroPreview>("Macro Spatial Retargeter");
    [MenuDisable("Macro Spatial Retargeter")]
    public static void Stop105() => Disable("Macro Spatial Retargeter");
    [MenuButton("Macro Drift Compensation", ButtonType.Toggle, Category = "Macros", Order = 4106, runOption = RunOption.Once, Description = "Preview. Apply bounded collision-aware local correction during allowed playback with immediate cancel.")]
    public static void Start106() => Enable<MacroPreview>("Macro Drift Compensation");
    [MenuDisable("Macro Drift Compensation")]
    public static void Stop106() => Disable("Macro Drift Compensation");
    [MenuButton("Macro Channel Mixer", ButtonType.Toggle, Category = "Macros", Order = 4107, runOption = RunOption.Once, Description = "Preview. Combine selected body, head and hand tracks into a validated new recording copy.")]
    public static void Start107() => Enable<MacroPreview>("Macro Channel Mixer");
    [MenuDisable("Macro Channel Mixer")]
    public static void Stop107() => Disable("Macro Channel Mixer");
    [MenuButton("Macro Route Gate Validator", ButtonType.Toggle, Category = "Macros", Order = 4108, runOption = RunOption.Once, Description = "Preview. Check ordered authored checkpoints and interval constraints against a recording.")]
    public static void Start108() => Enable<MacroPreview>("Macro Route Gate Validator");
    [MenuDisable("Macro Route Gate Validator")]
    public static void Stop108() => Disable("Macro Route Gate Validator");
}
