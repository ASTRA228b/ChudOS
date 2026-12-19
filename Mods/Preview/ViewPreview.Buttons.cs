// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class ViewPreview
{
    [MenuButton("Echolocation", ButtonType.Toggle, Category = "Visuals", Order = 4029, runOption = RunOption.Once, Description = "Preview. Reveal a bounded pool of surface samples from an expanding local scan pulse.")]
    public static void Start29() => Enable<ViewPreview>("Echolocation");
    [MenuDisable("Echolocation")]
    public static void Stop29() => Disable("Echolocation");
    [MenuButton("Motion Comfort Vignette", ButtonType.Toggle, Category = "Visuals", Order = 4030, runOption = RunOption.Once, Description = "Preview. Fade a local peripheral overlay from measured movement with a user-set ceiling.")]
    public static void Start30() => Enable<ViewPreview>("Motion Comfort Vignette");
    [MenuDisable("Motion Comfort Vignette")]
    public static void Stop30() => Disable("Motion Comfort Vignette");
    [MenuButton("Accessibility Contrast Mode", ButtonType.Toggle, Category = "Visuals", Order = 4031, runOption = RunOption.Once, Description = "Preview. Apply reversible contrast treatment to ChudOS-owned labels and overlays.")]
    public static void Start31() => Enable<ViewPreview>("Accessibility Contrast Mode");
    [MenuDisable("Accessibility Contrast Mode")]
    public static void Stop31() => Disable("Accessibility Contrast Mode");
    [MenuButton("Waterline Visualizer", ButtonType.Toggle, Category = "Visuals", Order = 4032, runOption = RunOption.Once, Description = "Preview. Outline intersections with confirmed water volumes and show measured depth.")]
    public static void Start32() => Enable<ViewPreview>("Waterline Visualizer");
    [MenuDisable("Waterline Visualizer")]
    public static void Stop32() => Disable("Waterline Visualizer");
    [MenuButton("Rope Tension Overlay", ButtonType.Toggle, Category = "Visuals", Order = 4033, runOption = RunOption.Once, Description = "Preview. Display estimated rope extension and force direction for supported rope interactions.")]
    public static void Start33() => Enable<ViewPreview>("Rope Tension Overlay");
    [MenuDisable("Rope Tension Overlay")]
    public static void Stop33() => Disable("Rope Tension Overlay");
    [MenuButton("Collision Normal Field", ButtonType.Toggle, Category = "Visuals", Order = 4034, runOption = RunOption.Once, Description = "Preview. Show a bounded neighborhood of contact samples and their normal vectors.")]
    public static void Start34() => Enable<ViewPreview>("Collision Normal Field");
    [MenuDisable("Collision Normal Field")]
    public static void Stop34() => Disable("Collision Normal Field");
    [MenuButton("Bounce Trajectory Planner", ButtonType.Toggle, Category = "Visuals", Order = 4035, runOption = RunOption.Once, Description = "Preview. Predict a bounded sequence of local ballistic reflections against nearby colliders.")]
    public static void Start35() => Enable<ViewPreview>("Bounce Trajectory Planner");
    [MenuDisable("Bounce Trajectory Planner")]
    public static void Stop35() => Disable("Bounce Trajectory Planner");
    [MenuButton("World Audio Spectrum", ButtonType.Toggle, Category = "Visuals", Order = 4036, runOption = RunOption.Once, Description = "Preview. Display frequency bands from available local audio using a cached FFT buffer.")]
    public static void Start36() => Enable<ViewPreview>("World Audio Spectrum");
    [MenuDisable("World Audio Spectrum")]
    public static void Stop36() => Disable("World Audio Spectrum");
    [MenuButton("Occlusion Frustum Viewer", ButtonType.Toggle, Category = "Visuals", Order = 4037, runOption = RunOption.Once, Description = "Preview. Visualize an owned camera's frustum and sampled occlusion boundaries.")]
    public static void Start37() => Enable<ViewPreview>("Occlusion Frustum Viewer");
    [MenuDisable("Occlusion Frustum Viewer")]
    public static void Stop37() => Disable("Occlusion Frustum Viewer");
    [MenuButton("Rope Path Prediction", ButtonType.Toggle, Category = "Visuals", Order = 4038, runOption = RunOption.Once, Description = "Preview. Preview a short estimated swing arc from current attachment and velocity.")]
    public static void Start38() => Enable<ViewPreview>("Rope Path Prediction");
    [MenuDisable("Rope Path Prediction")]
    public static void Stop38() => Disable("Rope Path Prediction");
    [MenuButton("Terrain Contour Scanner", ButtonType.Toggle, Category = "Visuals", Order = 4039, runOption = RunOption.Once, Description = "Preview. Build a bounded set of altitude contour lines from local terrain samples.")]
    public static void Start39() => Enable<ViewPreview>("Terrain Contour Scanner");
    [MenuDisable("Terrain Contour Scanner")]
    public static void Stop39() => Disable("Terrain Contour Scanner");
    [MenuButton("Hand Motion Vector Field", ButtonType.Toggle, Category = "Visuals", Order = 4040, runOption = RunOption.Once, Description = "Preview. Show short controller acceleration vectors along a bounded history.")]
    public static void Start40() => Enable<ViewPreview>("Hand Motion Vector Field");
    [MenuDisable("Hand Motion Vector Field")]
    public static void Stop40() => Disable("Hand Motion Vector Field");
}
