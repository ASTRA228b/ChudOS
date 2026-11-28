// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal sealed class RigStudio : ExpansionWindowFeature
{
    private VRRig? rig;
    private Vector3 position, left, right, poseA, poseB, savedScale;
    private Quaternion rotation;
    private float blend, next;
    private bool ownsRig, replay;
    private int frame;
    private readonly List<float[]> captured = new();
    private readonly Queue<Vector3> echo = new();
    private readonly Queue<GameObject> markers = new();
    protected override void Setup()
    {
        OpenWindow(872600 + Array.IndexOf(Modes, Mode), Mode);
        rig = VRRig.LocalRig;
        if (rig == null || !rig.enabled) { Unavailable("requires your normal enabled rig."); return; }
        savedScale = rig.transform.localScale; position = rig.transform.position; rotation = rig.transform.rotation; left = rig.leftHand.rigTarget.position; right = rig.rightHand.rigTarget.position;
        poseA = position; poseB = position + Vector3.up * 0.3f;
        ownsRig = Mode is not "Local Motion Capture Export" and not "Body Pose Recorder" and not "Pose Echo Stack";
        if (ownsRig) rig.enabled = false;
    }
    protected override void Tick()
    {
        if (rig == null || rig != VRRig.LocalRig) { Unavailable("the local rig changed."); return; }
        Vector3 body = CreativeTools.Position;
        if (ownsRig)
        {
            rig.leftHand.rigTarget.SetPositionAndRotation(CreativeTools.Left.position, CreativeTools.Left.rotation);
            rig.rightHand.rigTarget.SetPositionAndRotation(CreativeTools.Right.position, CreativeTools.Right.rotation);
            switch (Mode)
            {
                case "Inferred Body Tracking":
                    rig.transform.position = body;
                    rig.transform.rotation = Quaternion.Euler(Mathf.Clamp(Mathf.DeltaAngle(0, CreativeTools.Head.eulerAngles.x), -30, 30) * 0.3f, CreativeTools.Head.eulerAngles.y, 0); break;
                case "Gesture Puppet":
                    rig.transform.position = (CreativeTools.Left.position + CreativeTools.Right.position) * 0.5f;
                    rig.transform.rotation = Quaternion.LookRotation(CreativeTools.Right.forward, CreativeTools.Left.up); break;
                case "Hand-Tethered Rig": rig.transform.position = CreativeTools.Right.position - Vector3.up * 0.4f; break;
                case "Pose Blender": rig.transform.position = Vector3.Lerp(poseA, poseB, blend); break;
                case "Distance-Driven Rig Morph":
                    float stretch = Mathf.Clamp(Vector3.Distance(CreativeTools.Left.position, CreativeTools.Right.position), 0.1f, 2f);
                    rig.transform.position = body; rig.transform.localScale = Vector3.Scale(savedScale, new Vector3(Mathf.Clamp(stretch, 0.5f, 1.5f), 1f, 1f)); break;
                case "Spring Body": rig.transform.position = Vector3.Lerp(rig.transform.position, body + Vector3.up * Mathf.Sin(Time.time * 5f) * 0.15f, 1f - Mathf.Exp(-8f * Time.deltaTime)); break;
                case "Gesture Emote Bindings":
                    rig.transform.position = body;
                    if (A) rig.leftHand.rigTarget.position = CreativeTools.Head.position + Vector3.up * 0.4f;
                    if (X) rig.rightHand.rigTarget.position = CreativeTools.Head.position + Vector3.up * 0.4f;
                    break;
            }
        }
        if (Time.unscaledTime < next) return;
        next = Time.unscaledTime + 0.05f;
        if (Mode is "Body Pose Recorder" or "Local Motion Capture Export" && !replay && captured.Count < 2400)
            captured.Add(new[] { Time.unscaledTime, body.x, body.y, body.z, CreativeTools.Left.position.x, CreativeTools.Left.position.y, CreativeTools.Left.position.z, CreativeTools.Right.position.x, CreativeTools.Right.position.y, CreativeTools.Right.position.z });
        if (Mode == "Body Pose Recorder" && replay && captured.Count > 0)
        {
            var p = captured[frame++ % captured.Count];
            var marker = Shape("Pose Replay", PrimitiveType.Sphere, new Vector3(p[1], p[2], p[3]), Vector3.one * 0.08f); markers.Enqueue(marker);
        }
        if (Mode == "Pose Echo Stack")
        {
            echo.Enqueue(body);
            if (echo.Count > 20) { var marker = Shape("Delayed Pose Echo", PrimitiveType.Sphere, echo.Dequeue(), Vector3.one * 0.15f); markers.Enqueue(marker); }
        }
        while (markers.Count > 16) { var old = markers.Dequeue(); Objects.Remove(old); Destroy(old); }
    }
    protected override void Window(int id)
    {
        MenuHelper.Label("Local pose studio. Inferred tracking is cosmetic, not hardware full-body tracking.");
        if (Mode == "Pose Blender")
        {
            if (MenuHelper.Button("Capture A")) poseA = CreativeTools.Position;
            if (MenuHelper.Button("Capture B")) poseB = CreativeTools.Position;
            blend = MenuHelper.Slider(blend, 0, 1);
        }
        if (Mode is "Body Pose Recorder" or "Local Motion Capture Export")
        {
            MenuHelper.Label("Frames: " + captured.Count);
            if (Mode == "Body Pose Recorder") replay = MenuHelper.Toggle("Preview Body Path", replay);
            if (MenuHelper.Button("Clear Recording")) { captured.Clear(); frame = 0; }
            if (MenuHelper.Button("Export Local Capture")) File.WriteAllText(Path.Combine(FileManager.RootFolder, "RigCapture.json"), Newtonsoft.Json.JsonConvert.SerializeObject(captured));
        }
        GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        if (ownsRig && rig != null) { rig.transform.localScale = savedScale; rig.transform.SetPositionAndRotation(position, rotation); rig.leftHand.rigTarget.position = left; rig.rightHand.rigTarget.position = right; rig.enabled = true; }
        base.Cleanup();
    }
    private static readonly string[] Modes = { "Inferred Body Tracking", "Gesture Puppet", "Body Pose Recorder", "Pose Echo Stack", "Hand-Tethered Rig", "Pose Blender", "Distance-Driven Rig Morph", "Spring Body", "Gesture Emote Bindings", "Local Motion Capture Export" };
    [MenuButton("Inferred Body Tracking", ButtonType.Toggle, Category = "Rig", Order = 1600, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start0() => Enable<RigStudio>("Inferred Body Tracking");
    [MenuDisable("Inferred Body Tracking")]
    public static void Stop0() => Disable("Inferred Body Tracking");
    [MenuButton("Gesture Puppet", ButtonType.Toggle, Category = "Rig", Order = 1601, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start1() => Enable<RigStudio>("Gesture Puppet");
    [MenuDisable("Gesture Puppet")]
    public static void Stop1() => Disable("Gesture Puppet");
    [MenuButton("Body Pose Recorder", ButtonType.Toggle, Category = "Rig", Order = 1602, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start2() => Enable<RigStudio>("Body Pose Recorder");
    [MenuDisable("Body Pose Recorder")]
    public static void Stop2() => Disable("Body Pose Recorder");
    [MenuButton("Pose Echo Stack", ButtonType.Toggle, Category = "Rig", Order = 1603, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start3() => Enable<RigStudio>("Pose Echo Stack");
    [MenuDisable("Pose Echo Stack")]
    public static void Stop3() => Disable("Pose Echo Stack");
    [MenuButton("Hand-Tethered Rig", ButtonType.Toggle, Category = "Rig", Order = 1604, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start4() => Enable<RigStudio>("Hand-Tethered Rig");
    [MenuDisable("Hand-Tethered Rig")]
    public static void Stop4() => Disable("Hand-Tethered Rig");
    [MenuButton("Pose Blender", ButtonType.Toggle, Category = "Rig", Order = 1605, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start5() => Enable<RigStudio>("Pose Blender");
    [MenuDisable("Pose Blender")]
    public static void Stop5() => Disable("Pose Blender");
    [MenuButton("Distance-Driven Rig Morph", ButtonType.Toggle, Category = "Rig", Order = 1606, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start6() => Enable<RigStudio>("Distance-Driven Rig Morph");
    [MenuDisable("Distance-Driven Rig Morph")]
    public static void Stop6() => Disable("Distance-Driven Rig Morph");
    [MenuButton("Spring Body", ButtonType.Toggle, Category = "Rig", Order = 1607, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start7() => Enable<RigStudio>("Spring Body");
    [MenuDisable("Spring Body")]
    public static void Stop7() => Disable("Spring Body");
    [MenuButton("Gesture Emote Bindings", ButtonType.Toggle, Category = "Rig", Order = 1608, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start8() => Enable<RigStudio>("Gesture Emote Bindings");
    [MenuDisable("Gesture Emote Bindings")]
    public static void Stop8() => Disable("Gesture Emote Bindings");
    [MenuButton("Local Motion Capture Export", ButtonType.Toggle, Category = "Rig", Order = 1609, runOption = RunOption.Once, Controls = "(A)(X)", Description = "Pose studio with cleanup on disable; capture tools export locally.")]
    public static void Start9() => Enable<RigStudio>("Local Motion Capture Export");
    [MenuDisable("Local Motion Capture Export")]
    public static void Stop9() => Disable("Local Motion Capture Export");
}
