// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class PropPreview
{
    [MenuButton("Magnet Wand", ButtonType.Toggle, Category = "Holdables", Order = 4056, runOption = RunOption.Once, Description = "Preview. Attract and repel only locally owned sandbox props inside a bounded field.")]
    public static void Start56() => Enable<PropPreview>("Magnet Wand");
    [MenuDisable("Magnet Wand")]
    public static void Stop56() => Disable("Magnet Wand");
    [MenuButton("Grabber Claw", ButtonType.Toggle, Category = "Holdables", Order = 4057, runOption = RunOption.Once, Description = "Preview. Articulate a physical claw to pick up supported local props.")]
    public static void Start57() => Enable<PropPreview>("Grabber Claw");
    [MenuDisable("Grabber Claw")]
    public static void Stop57() => Disable("Grabber Claw");
    [MenuButton("Drawing Tablet", ButtonType.Toggle, Category = "Holdables", Order = 4058, runOption = RunOption.Once, Description = "Preview. Paint and erase a bounded 2D canvas and export its pixels locally.")]
    public static void Start58() => Enable<PropPreview>("Drawing Tablet");
    [MenuDisable("Drawing Tablet")]
    public static void Stop58() => Disable("Drawing Tablet");
    [MenuButton("Pocket Abacus", ButtonType.Toggle, Category = "Holdables", Order = 4059, runOption = RunOption.Once, Description = "Preview. Slide constrained beads and display their represented number.")]
    public static void Start59() => Enable<PropPreview>("Pocket Abacus");
    [MenuDisable("Pocket Abacus")]
    public static void Stop59() => Disable("Pocket Abacus");
    [MenuButton("Pocket Calculator", ButtonType.Toggle, Category = "Holdables", Order = 4060, runOption = RunOption.Once, Description = "Preview. Evaluate a bounded arithmetic expression on a handheld keypad.")]
    public static void Start60() => Enable<PropPreview>("Pocket Calculator");
    [MenuDisable("Pocket Calculator")]
    public static void Stop60() => Disable("Pocket Calculator");
    [MenuButton("Signal Lantern", ButtonType.Toggle, Category = "Holdables", Order = 4061, runOption = RunOption.Once, Description = "Preview. Encode and decode bounded Morse sequences with opt-in visual replicas.")]
    public static void Start61() => Enable<PropPreview>("Signal Lantern");
    [MenuDisable("Signal Lantern")]
    public static void Stop61() => Disable("Signal Lantern");
    [MenuButton("Pocket Gyroscope", ButtonType.Toggle, Category = "Holdables", Order = 4062, runOption = RunOption.Once, Description = "Preview. Interact with nested gimbals and observe their orientation response.")]
    public static void Start62() => Enable<PropPreview>("Pocket Gyroscope");
    [MenuDisable("Pocket Gyroscope")]
    public static void Stop62() => Disable("Pocket Gyroscope");
    [MenuButton("Kaleidoscope", ButtonType.Toggle, Category = "Holdables", Order = 4063, runOption = RunOption.Once, Description = "Preview. Rotate a procedural mirrored pattern with bounded render resolution.")]
    public static void Start63() => Enable<PropPreview>("Kaleidoscope");
    [MenuDisable("Kaleidoscope")]
    public static void Stop63() => Disable("Kaleidoscope");
    [MenuButton("Optical Prism", ButtonType.Toggle, Category = "Holdables", Order = 4064, runOption = RunOption.Once, Description = "Preview. Trace a small modeled beam through a prism using bounded refraction and dispersion.")]
    public static void Start64() => Enable<PropPreview>("Optical Prism");
    [MenuDisable("Optical Prism")]
    public static void Stop64() => Disable("Optical Prism");
    [MenuButton("Spring Scale", ButtonType.Toggle, Category = "Holdables", Order = 4065, runOption = RunOption.Once, Description = "Preview. Measure supported local Rigidbody weight-derived force and display calibrated units.")]
    public static void Start65() => Enable<PropPreview>("Spring Scale");
    [MenuDisable("Spring Scale")]
    public static void Stop65() => Disable("Spring Scale");
    [MenuButton("Origami Workbench", ButtonType.Toggle, Category = "Holdables", Order = 4066, runOption = RunOption.Once, Description = "Preview. Advance reversible paper-fold construction stages using an original mesh.")]
    public static void Start66() => Enable<PropPreview>("Origami Workbench");
    [MenuDisable("Origami Workbench")]
    public static void Stop66() => Disable("Origami Workbench");
    [MenuButton("Puzzle Cube", ButtonType.Toggle, Category = "Holdables", Order = 4067, runOption = RunOption.Once, Description = "Preview. Apply legal cube twists, scramble and check solved permutations.")]
    public static void Start67() => Enable<PropPreview>("Puzzle Cube");
    [MenuDisable("Puzzle Cube")]
    public static void Stop67() => Disable("Puzzle Cube");
}
