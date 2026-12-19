// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Movement;

internal sealed class FinalLocomotion : BetaFeature
{
    private Vector3 left, right, leftVelocity, rightVelocity;
    private bool charging;
    private float charge, fuel = 1f;
    protected override void Setup() { left = CreativeTools.Left.position; right = CreativeTools.Right.position; }
    protected override void Tick()
    {
        float dt = Mathf.Max(.001f, Time.unscaledDeltaTime);
        leftVelocity = Vector3.ClampMagnitude((CreativeTools.Left.position - left) / dt, 12f);
        rightVelocity = Vector3.ClampMagnitude((CreativeTools.Right.position - right) / dt, 12f);
        left = CreativeTools.Left.position; right = CreativeTools.Right.position;
    }
    protected override void PhysicsTick()
    {
        if (ChudOS.Core.Main.IsMenuOpen) { charging = false; charge = 0; return; }
        bool ground = CreativeTools.Ground(out _);
        var body = CreativeTools.Body;
        float dt = Mathf.Min(Time.fixedDeltaTime, .04f);
        switch (Mode)
        {
            case "Ski Pole Locomotion":
                if (LG && Physics.Raycast(left, Vector3.down, .9f * CreativeTools.Scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore)) body.linearVelocity -= Vector3.ProjectOnPlane(leftVelocity, Vector3.up) * (dt * 3f);
                if (RG && Physics.Raycast(right, Vector3.down, .9f * CreativeTools.Scale, NoClipState.CollisionLayers, QueryTriggerInteraction.Ignore)) body.linearVelocity -= Vector3.ProjectOnPlane(rightVelocity, Vector3.up) * (dt * 3f);
                break;
            case "Roller Skates":
                if (ground)
                {
                    Vector3 v = body.linearVelocity, side = Vector3.Cross(Vector3.up, Forward);
                    v -= side * Vector3.Dot(v, side) * Mathf.Min(1f, dt * 9f);
                    if (LG || RG) v += Forward * dt * 2f;
                    body.linearVelocity = Vector3.ClampMagnitude(v, 12f);
                }
                break;
            case "Charge Jump":
                bool held = A || InputLib.RightTrigger;
                if (held && ground) { charge = Mathf.Min(1f, charge + dt); charging = true; }
                else if (!held && charging)
                {
                    if (ground) { var v = body.linearVelocity; v.y = (4f + charge * 6f) * Mathf.Sqrt(CreativeTools.Scale); body.linearVelocity = v; }
                    charging = false; charge = 0;
                }
                else if (!ground) { charging = false; charge = 0; }
                break;
            case "Directional Jump Jets":
                if ((LG || RG) && InputLib.RightTrigger && fuel > 0)
                { fuel = Mathf.Max(0, fuel - dt * .65f); body.linearVelocity += (CreativeTools.Right.forward + Vector3.up) * (dt * 12f); }
                else fuel = Mathf.Min(1f, fuel + dt * (ground ? .8f : .15f));
                break;
        }
    }
    [MenuButton("Ski Pole Locomotion", ButtonType.Toggle, Category = "Movement", Order = 3500, runOption = RunOption.Once, Controls = "Grip + hand strokes", Description = "Push against nearby ground with either hand to propel yourself.")]
    public static void StartPoles() => Enable<FinalLocomotion>("Ski Pole Locomotion");
    [MenuDisable("Ski Pole Locomotion")] public static void StopPoles() => Disable("Ski Pole Locomotion");
    [MenuButton("Roller Skates", ButtonType.Toggle, Category = "Movement", Order = 3501, runOption = RunOption.Once, Controls = "Grip to accelerate", Description = "Grounded directional skating with lateral traction.")]
    public static void StartSkates() => Enable<FinalLocomotion>("Roller Skates");
    [MenuDisable("Roller Skates")] public static void StopSkates() => Disable("Roller Skates");
    [MenuButton("Charge Jump", ButtonType.Toggle, Category = "Movement", Order = 3502, runOption = RunOption.Once, Controls = "Hold A / Space / RT, release", Description = "Charge a grounded jump; airborne charging cannot trigger another jump.")]
    public static void StartJump() => Enable<FinalLocomotion>("Charge Jump");
    [MenuDisable("Charge Jump")] public static void StopJump() => Disable("Charge Jump");
    [MenuButton("Directional Jump Jets", ButtonType.Toggle, Category = "Movement", Order = 3503, runOption = RunOption.Once, Controls = "Grip + RT", Description = "Short hand-directed thrust bursts with a recharging fuel supply.")]
    public static void StartJets() => Enable<FinalLocomotion>("Directional Jump Jets");
    [MenuDisable("Directional Jump Jets")] public static void StopJets() => Disable("Directional Jump Jets");
}
