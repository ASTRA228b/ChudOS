// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
// Native gadget member names verified against the installed game; reference: Malachi's Menu Reborn.
using System.Reflection;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
using GorillaLocomotion.Gameplay;
namespace ChudOS.Mods.Expansion;
internal sealed class NativeGadgetControls : ExpansionWindowFeature
{
    private static SIGadget[] gadgets = Array.Empty<SIGadget>();
    private static float nextLookup;
    private readonly Dictionary<(SIGadget, FieldInfo), float> original = new();
    private readonly List<(SIGadget Gadget, FieldInfo Field, float Initial)> fields = new();
    private readonly Dictionary<SIGadget, (FieldInfo Fuel, FieldInfo Capacity)> fuelFields = new();
    private string type = "";
    private string[] names = Array.Empty<string>();
    private float multiplier = 1.5f, nextBind;
    private bool refill;
    protected override void Setup()
    {
        multiplier = Beta4Preferences.GadgetPower;
        (type, names, refill) = Mode switch
        {
            "Thruster Control" => ("SIGadgetWristJet", new[] { "jetForce", "maxHorizontalSpeed", "maxVerticalSpeed" }, true),
            "SuperTag Yo-Yo Control" => ("SIGadgetDashYoyo", new[] { "_maxDashSpeed", "_throwMultiplier" }, false),
            "Extendo Stilts" => ("SIGadgetStilt", new[] { "maxLength", "maxArmLength", "extendSpeed", "retractSpeed" }, false),
            "Motorized Stilts" => ("SIGadgetStilt", new[] { "rotateSpeedFactor" }, false),
            "Tentacle Control" => ("SIGadgetTentacleArm", new[] { "maxTentacleLength", "LengthFactor", "MaxTentacleJumpSpeed" }, true),
            "SuperTag Zipline Control" => ("SIGadgetLaserZipline", new[] { "_speedBoost", "speedBoostVelocityCap" }, false),
            "AirGrab Control" => ("SIGadgetAirGrab", new[] { "_maxHoldTime", "_maxDashSpeed" }, false),
            "AirJuke Control" => ("SIGadgetAirJuke", new[] { "m_handMaxSpeed", "_maxDashSpeed", "m_minDashSpeed" }, false),
            _ => throw new InvalidOperationException("Unknown gadget control.")
        };
        OpenWindow(871420 + Array.IndexOf(Modes, Mode), Mode);
    }
    protected override void Tick()
    {
        if (!ExperimentalRoomGuard.Allowed()) { Unavailable("requires a private MODDED room while Experimental Room Guard is enabled."); return; }
        if (Time.unscaledTime >= nextLookup) { nextLookup = Time.unscaledTime + 1f; gadgets = UnityEngine.Object.FindObjectsByType<SIGadget>(FindObjectsSortMode.None); }
        if (Time.unscaledTime >= nextBind)
        {
            nextBind = Time.unscaledTime + 1f; fields.Clear(); fuelFields.Clear();
            foreach (var gadget in gadgets)
            {
                if (gadget == null || gadget.GetType().Name != type || gadget.gameEntity == null || !gadget.gameEntity.IsHeldOrSnappedByLocalPlayer) continue;
                var fuel = gadget.GetType().GetField("currentFuel", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var capacity = gadget.GetType().GetField("fuelSize", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                if (fuel != null && capacity != null) fuelFields[gadget] = (fuel, capacity);
                foreach (string name in names)
                {
                    var field = gadget.GetType().GetField(name, BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                    if (field == null || field.FieldType != typeof(float)) continue;
                    var key = (gadget, field);
                    if (!original.TryGetValue(key, out float value)) { value = (float)field.GetValue(gadget); original.Add(key, value); }
                    fields.Add((gadget, field, value));
                }
            }
        }
        foreach (var field in fields)
        {
            if (field.Gadget == null || field.Gadget.gameEntity == null || !field.Gadget.gameEntity.IsHeldOrSnappedByLocalPlayer) continue;
            field.Field.SetValue(field.Gadget, Mathf.Clamp(field.Initial * multiplier, 0.01f, 60f));
        }
        if (refill) foreach (var pair in fuelFields) if (pair.Key != null && pair.Key.gameEntity != null && pair.Key.gameEntity.IsHeldOrSnappedByLocalPlayer) pair.Value.Fuel.SetValue(pair.Key, pair.Value.Capacity.GetValue(pair.Key));
    }
    protected override void Window(int id)
    {
        MenuHelper.Label("Equip this gadget in SuperTag. Only your own equipped gadget is changed.");
        MenuHelper.Label("Multiplier: " + multiplier.ToString("F2")); multiplier = MenuHelper.Slider(multiplier, 0.5f, 3f);
        if (type == "SIGadgetWristJet" || type == "SIGadgetTentacleArm") refill = MenuHelper.Toggle("Refill fuel", refill);
        MenuHelper.Label("Bound fields: " + fields.Count);
        GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        foreach (var pair in original) if (pair.Key.Item1 != null) pair.Key.Item2.SetValue(pair.Key.Item1, pair.Value);
        original.Clear(); fields.Clear(); base.Cleanup();
    }
    private static readonly string[] Modes = { "Thruster Control", "SuperTag Yo-Yo Control", "Extendo Stilts", "Motorized Stilts", "Tentacle Control", "SuperTag Zipline Control", "AirGrab Control", "AirJuke Control" };
    [MenuButton("Thruster Control", ButtonType.Toggle, Category = "Movement", Order = 1100, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start0() => Enable<NativeGadgetControls>("Thruster Control");
    [MenuDisable("Thruster Control")]
    public static void Stop0() => Disable("Thruster Control");
    [MenuButton("SuperTag Yo-Yo Control", ButtonType.Toggle, Category = "Movement", Order = 1101, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start1() => Enable<NativeGadgetControls>("SuperTag Yo-Yo Control");
    [MenuDisable("SuperTag Yo-Yo Control")]
    public static void Stop1() => Disable("SuperTag Yo-Yo Control");
    [MenuButton("Extendo Stilts", ButtonType.Toggle, Category = "Movement", Order = 1102, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start2() => Enable<NativeGadgetControls>("Extendo Stilts");
    [MenuDisable("Extendo Stilts")]
    public static void Stop2() => Disable("Extendo Stilts");
    [MenuButton("Motorized Stilts", ButtonType.Toggle, Category = "Movement", Order = 1103, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start3() => Enable<NativeGadgetControls>("Motorized Stilts");
    [MenuDisable("Motorized Stilts")]
    public static void Stop3() => Disable("Motorized Stilts");
    [MenuButton("Tentacle Control", ButtonType.Toggle, Category = "Movement", Order = 1104, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start4() => Enable<NativeGadgetControls>("Tentacle Control");
    [MenuDisable("Tentacle Control")]
    public static void Stop4() => Disable("Tentacle Control");
    [MenuButton("SuperTag Zipline Control", ButtonType.Toggle, Category = "Movement", Order = 1105, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start5() => Enable<NativeGadgetControls>("SuperTag Zipline Control");
    [MenuDisable("SuperTag Zipline Control")]
    public static void Stop5() => Disable("SuperTag Zipline Control");
    [MenuButton("AirGrab Control", ButtonType.Toggle, Category = "Movement", Order = 1106, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start6() => Enable<NativeGadgetControls>("AirGrab Control");
    [MenuDisable("AirGrab Control")]
    public static void Stop6() => Disable("AirGrab Control");
    [MenuButton("AirJuke Control", ButtonType.Toggle, Category = "Movement", Order = 1107, runOption = RunOption.Once, Description = "Configure your equipped native gadget; restores original values on disable.")]
    public static void Start7() => Enable<NativeGadgetControls>("AirJuke Control");
    [MenuDisable("AirJuke Control")]
    public static void Stop7() => Disable("AirJuke Control");
    [MenuButton("Feather Fall", ButtonType.Toggle, Category = "Movement", Order = 1110, runOption = RunOption.FixedUpdate, Description = "Limit downward speed while airborne without changing the world's gravity.")]
    public static void FeatherFall()
    {
        if (!PortTools.Ready) return;
        var body = GorillaTagger.Instance.rigidbody;
        if (body.linearVelocity.y < -3f) body.linearVelocity = new Vector3(body.linearVelocity.x, -3f, body.linearVelocity.z);
    }
    [MenuButton("Rope Winch Ride", ButtonType.Toggle, Category = "Movement", Order = 1111, Controls = "(RG)", runOption = RunOption.FixedUpdate, Description = "Hold RG near a rope and point your hand to winch your own body along it.")]
    public static void RopeWinch()
    {
        if (!PortTools.Ready || !InputLib.RightGrab) return;
        if (Physics.SphereCast(CreativeTools.Right.position, 0.3f, CreativeTools.Right.forward, out var hit, 3f) && hit.collider.GetComponentInParent<GorillaRopeSwing>() != null)
            GorillaTagger.Instance.rigidbody.AddForce(CreativeTools.Right.forward * 12f, ForceMode.Acceleration);
    }
}
