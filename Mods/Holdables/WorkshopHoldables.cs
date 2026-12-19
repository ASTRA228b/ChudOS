// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Libraries;
using ChudOS.Mods.Movement;
using ChudOS.Mods.Settings;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Holdables;

internal sealed class WorkshopHoldables : BetaFeature
{
    private Transform? tool;
    private TextMesh? readout;
    private LineRenderer? guide;
    private AudioSource? audio;
    private AudioClip? tone;
    private float nextText, nextTone;
    protected override void Setup()
    {
        tool = Shape("Workshop Handle", PrimitiveType.Cube, CreativeTools.Right.position, new Vector3(.035f, .11f, .025f)).transform;
        readout = Label(Mode, CreativeTools.Right.position, .008f);
        guide = Line("Workshop Guide", Mode == "Drawing Compass" ? 48 : 3, Mode == "Drawing Compass");
        if (Mode == "Tuning Fork")
        {
            tone = AudioClip.Create("ChudOS Tuning Fork", 22050, 1, 44100, false);
            var samples = new float[22050];
            for (int i = 0; i < samples.Length; i++) samples[i] = Mathf.Sin(i * Mathf.PI * 880f / 44100f) * Mathf.Exp(-i / 5000f) * .2f;
            tone.SetData(samples, 0); audio = tool.gameObject.AddComponent<AudioSource>(); audio.spatialBlend = 1f; audio.maxDistance = 4f;
        }
    }
    protected override void Tick()
    {
        var hand = ExpansionPreferences.LeftHand ? CreativeTools.Left : CreativeTools.Right;
        tool!.SetPositionAndRotation(hand.position, hand.rotation);
        SharedHoldables.EquipVisual(this, ExpansionPreferences.LeftHand ? 0 : 1, Mode, gameObject);
        readout!.transform.SetPositionAndRotation(hand.position + hand.up * .12f, CreativeTools.Head.rotation);
        string value = Mode;
        var origin = hand.position;
        switch (Mode)
        {
            case "Laser Distance Meter":
                bool hit = Physics.Raycast(origin, hand.forward, out var target, 100f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
                guide!.SetPosition(0, origin); guide.SetPosition(1, hit ? target.point : origin + hand.forward * 10f); guide.SetPosition(2, hit ? target.point : origin + hand.forward * 10f);
                value = hit ? target.distance.ToString("F2") + " m" : "No surface within 100 m";
                break;
            case "Protractor":
                guide!.SetPosition(0, origin + CreativeTools.Left.forward * .25f); guide.SetPosition(1, origin); guide.SetPosition(2, origin + CreativeTools.Right.forward * .25f);
                value = Vector3.Angle(CreativeTools.Left.forward, CreativeTools.Right.forward).ToString("F1") + " degrees";
                break;
            case "Plumb Bob":
                bool floor = Physics.Raycast(origin, Vector3.down, out var ground, 30f, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore);
                var bottom = floor ? ground.point : origin + Vector3.down * 3f;
                guide!.SetPosition(0, origin); guide.SetPosition(1, bottom); guide.SetPosition(2, bottom);
                value = floor ? "Drop: " + ground.distance.ToString("F2") + " m" : "No ground within 30 m";
                break;
            case "Drawing Compass":
                float radius = Mathf.Clamp(Vector3.Distance(CreativeTools.Left.position, CreativeTools.Right.position), .05f, 2f);
                CreativeTools.Circle(guide!, origin, hand.up, radius);
                value = "Radius: " + radius.ToString("F2") + " m";
                break;
            case "Tuning Fork":
                guide!.SetPosition(0, hand.TransformPoint(new Vector3(-.025f, .04f, 0))); guide.SetPosition(1, hand.TransformPoint(new Vector3(0, -.01f, 0))); guide.SetPosition(2, hand.TransformPoint(new Vector3(.025f, .04f, 0)));
                if (Time.unscaledTime >= nextTone && (A || InputLib.RightTrigger || Vector3.Distance(CreativeTools.Left.position, CreativeTools.Right.position) < .1f))
                { nextTone = Time.unscaledTime + .6f; audio!.PlayOneShot(tone); }
                value = "440 Hz / A4";
                break;
        }
        if (Time.unscaledTime >= nextText) { nextText = Time.unscaledTime + .1f; readout.text = value; }
    }
    protected override void Cleanup() { SharedHoldables.RemoveOwner(this); if (audio != null) audio.Stop(); if (tone != null) Destroy(tone); }
    [MenuButton("Laser Distance Meter", ButtonType.Toggle, Category = "Holdables", Order = 3600, runOption = RunOption.Once, Description = "Handheld laser measurement to the surface you point at. Local readout.")]
    public static void StartLaser() => Enable<WorkshopHoldables>("Laser Distance Meter");
    [MenuDisable("Laser Distance Meter")] public static void StopLaser() => Disable("Laser Distance Meter");
    [MenuButton("Protractor", ButtonType.Toggle, Category = "Holdables", Order = 3601, runOption = RunOption.Once, Description = "Measure the angle between your two controller directions.")]
    public static void StartProtractor() => Enable<WorkshopHoldables>("Protractor");
    [MenuDisable("Protractor")] public static void StopProtractor() => Disable("Protractor");
    [MenuButton("Plumb Bob", ButtonType.Toggle, Category = "Holdables", Order = 3602, runOption = RunOption.Once, Description = "A vertical gravity guide with ground-clearance measurement.")]
    public static void StartPlumb() => Enable<WorkshopHoldables>("Plumb Bob");
    [MenuDisable("Plumb Bob")] public static void StopPlumb() => Disable("Plumb Bob");
    [MenuButton("Drawing Compass", ButtonType.Toggle, Category = "Holdables", Order = 3603, runOption = RunOption.Once, Description = "Use hand spacing to lay out a measured circle in the world.")]
    public static void StartCompass() => Enable<WorkshopHoldables>("Drawing Compass");
    [MenuDisable("Drawing Compass")] public static void StopCompass() => Disable("Drawing Compass");
    [MenuButton("Tuning Fork", ButtonType.Toggle, Category = "Holdables", Order = 3604, runOption = RunOption.Once, Controls = "Tap hands / A / RT", Description = "A locally audible A4 tuning fork with a decaying synthesized tone.")]
    public static void StartFork() => Enable<WorkshopHoldables>("Tuning Fork");
    [MenuDisable("Tuning Fork")] public static void StopFork() => Disable("Tuning Fork");
}
