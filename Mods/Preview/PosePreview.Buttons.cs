// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class PosePreview
{
    [MenuButton("Seated Rig Calibration", ButtonType.Toggle, Category = "Rig", Order = 4013, runOption = RunOption.Once, Description = "Preview. Capture a seated neutral pose and apply a reversible model-only torso and hand offset profile.")]
    public static void Start13() => Enable<PosePreview>("Seated Rig Calibration");
    [MenuDisable("Seated Rig Calibration")]
    public static void Stop13() => Disable("Seated Rig Calibration");
    [MenuButton("Slope-Aligned Rig", ButtonType.Toggle, Category = "Rig", Order = 4014, runOption = RunOption.Once, Description = "Preview. Orient the cosmetic torso against measured support slopes with angular limits.")]
    public static void Start14() => Enable<PosePreview>("Slope-Aligned Rig");
    [MenuDisable("Slope-Aligned Rig")]
    public static void Stop14() => Disable("Slope-Aligned Rig");
    [MenuButton("Prop-Aware Hand Poses", ButtonType.Toggle, Category = "Rig", Order = 4015, runOption = RunOption.Once, Description = "Preview. Choose cosmetic grip poses from the currently held ChudOS prop's grip metadata.")]
    public static void Start15() => Enable<PosePreview>("Prop-Aware Hand Poses");
    [MenuDisable("Prop-Aware Hand Poses")]
    public static void Stop15() => Disable("Prop-Aware Hand Poses");
    [MenuButton("Upper-Body Look Limiter", ButtonType.Toggle, Category = "Rig", Order = 4016, runOption = RunOption.Once, Description = "Preview. Bound cosmetic neck and head rotation with smooth recovery to the torso.")]
    public static void Start16() => Enable<PosePreview>("Upper-Body Look Limiter");
    [MenuDisable("Upper-Body Look Limiter")]
    public static void Stop16() => Disable("Upper-Body Look Limiter");
    [MenuButton("Center-of-Mass Rig Lean", ButtonType.Toggle, Category = "Rig", Order = 4017, runOption = RunOption.Once, Description = "Preview. Animate cosmetic torso lean from estimated acceleration and turn rate.")]
    public static void Start17() => Enable<PosePreview>("Center-of-Mass Rig Lean");
    [MenuDisable("Center-of-Mass Rig Lean")]
    public static void Stop17() => Disable("Center-of-Mass Rig Lean");
    [MenuButton("Joint Limit Rig", ButtonType.Toggle, Category = "Rig", Order = 4018, runOption = RunOption.Once, Description = "Preview. Constrain cosmetic hand reach and neck angles without altering tracked controller inputs.")]
    public static void Start18() => Enable<PosePreview>("Joint Limit Rig");
    [MenuDisable("Joint Limit Rig")]
    public static void Stop18() => Disable("Joint Limit Rig");
    [MenuButton("Pose Contact Locks", ButtonType.Toggle, Category = "Rig", Order = 4019, runOption = RunOption.Once, Description = "Preview. Anchor cosmetic hands to moving locally owned props until explicitly released.")]
    public static void Start19() => Enable<PosePreview>("Pose Contact Locks");
    [MenuDisable("Pose Contact Locks")]
    public static void Stop19() => Disable("Pose Contact Locks");
    [MenuButton("Breathing Rig", ButtonType.Toggle, Category = "Rig", Order = 4020, runOption = RunOption.Once, Description = "Preview. Apply a subtle procedural respiratory torso animation with clean pose restoration.")]
    public static void Start20() => Enable<PosePreview>("Breathing Rig");
    [MenuDisable("Breathing Rig")]
    public static void Stop20() => Disable("Breathing Rig");
}
