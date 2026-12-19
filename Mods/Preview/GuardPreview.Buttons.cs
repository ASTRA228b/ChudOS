// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class GuardPreview
{
    [MenuButton("Photosensitivity Guard", ButtonType.Toggle, Category = "Safety", Order = 4078, runOption = RunOption.Once, Description = "Preview. Rate-limit and soften flashing effects owned by ChudOS.")]
    public static void Start78() => Enable<GuardPreview>("Photosensitivity Guard");
    [MenuDisable("Photosensitivity Guard")]
    public static void Stop78() => Disable("Photosensitivity Guard");
    [MenuButton("Stuck Input Recovery", ButtonType.Toggle, Category = "Safety", Order = 4079, runOption = RunOption.Once, Description = "Preview. Detect and release stale synthetic input states created by ChudOS itself.")]
    public static void Start79() => Enable<GuardPreview>("Stuck Input Recovery");
    [MenuDisable("Stuck Input Recovery")]
    public static void Stop79() => Disable("Stuck Input Recovery");
    [MenuButton("Rolling Audio Level Meter", ButtonType.Toggle, Category = "Safety", Order = 4080, runOption = RunOption.Once, Description = "Preview. Show rolling peak and average levels in dBFS for supported local sources.")]
    public static void Start80() => Enable<GuardPreview>("Rolling Audio Level Meter");
    [MenuDisable("Rolling Audio Level Meter")]
    public static void Stop80() => Disable("Rolling Audio Level Meter");
    [MenuButton("Frame Spike Capture", ButtonType.Toggle, Category = "Safety", Order = 4081, runOption = RunOption.Once, Description = "Preview. Capture a short rolling timing snapshot when an observed frame exceeds a threshold.")]
    public static void Start81() => Enable<GuardPreview>("Frame Spike Capture");
    [MenuDisable("Frame Spike Capture")]
    public static void Stop81() => Disable("Frame Spike Capture");
    [MenuButton("Replica Quarantine", ButtonType.Toggle, Category = "Safety", Order = 4082, runOption = RunOption.Once, Description = "Preview. Ignore a selected peer's optional companion effects and clear its existing replicas locally.")]
    public static void Start82() => Enable<GuardPreview>("Replica Quarantine");
    [MenuDisable("Replica Quarantine")]
    public static void Stop82() => Disable("Replica Quarantine");
    [MenuButton("Controller Loss Fail-Safe", ButtonType.Toggle, Category = "Safety", Order = 4083, runOption = RunOption.Once, Description = "Preview. Suspend ChudOS controller-driven features when the required device disappears.")]
    public static void Start83() => Enable<GuardPreview>("Controller Loss Fail-Safe");
    [MenuDisable("Controller Loss Fail-Safe")]
    public static void Stop83() => Disable("Controller Loss Fail-Safe");
    [MenuButton("Local Content Import Validator", ButtonType.Toggle, Category = "Safety", Order = 4084, runOption = RunOption.Once, Description = "Preview. Validate allowlisted audio, macro and data formats with bounded size before import.")]
    public static void Start84() => Enable<GuardPreview>("Local Content Import Validator");
    [MenuDisable("Local Content Import Validator")]
    public static void Stop84() => Disable("Local Content Import Validator");
    [MenuButton("Render Budget Guard", ButtonType.Toggle, Category = "Safety", Order = 4085, runOption = RunOption.Once, Description = "Preview. Adapt ChudOS-owned effect counts using a reversible frame-budget controller and hysteresis.")]
    public static void Start85() => Enable<GuardPreview>("Render Budget Guard");
    [MenuDisable("Render Budget Guard")]
    public static void Stop85() => Disable("Render Budget Guard");
}
