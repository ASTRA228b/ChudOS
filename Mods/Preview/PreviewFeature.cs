// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal abstract class PreviewFeature : ExpansionWindowFeature
{
    protected string Status = "Ready";
    protected float Amount = .5f;
    protected Vector2 Scroll;
    protected abstract void Panel();
    private static readonly Dictionary<string, int> WindowIds = new(StringComparer.Ordinal);
    private static readonly HashSet<string> PointerModes = new(StringComparer.Ordinal)
    {
        "Mute Gun",
        "Magnetic Rail Grind",
        "Projectile Target Painter",
        "Projectile Ring Gate Course",
        "Projectile Ricochet Course",
        "Projectile Intercept Trainer",
        "Mini Tower Defense",
        "Co-op Route Relay",
        "Macro Route Gate Validator",
        "Rope Tension Overlay",
        "Rope Path Prediction"
    };
    protected void Open()
    {
        if (!WindowIds.TryGetValue(Mode, out int id))
            WindowIds[Mode] = id = 930000 + WindowIds.Count;
        OpenWindow(id, Mode);
        if (PointerModes.Contains(Mode))
            PortTools.ClaimPointer(Mode);
    }

    protected static bool PointingAllowed
    {
        get
        {
            if (UnityEngine.XR.XRSettings.isDeviceActive)
                return true;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (mouse == null || !Application.isFocused || ChudOS.Core.Main.IsMenuOpen)
                return false;
            var p = mouse.position.ReadValue();
            return !GUIManager.ContainsPointer(new Vector2(p.x, Screen.height - p.y));
        }
    }

    protected bool PickSurface(out Vector3 point, out Vector3 normal)
    {
        if (!PointingAllowed)
        {
            point = Vector3.zero;
            normal = Vector3.up;
            primary = false;
            GunLib.Hide();
            return false;
        }

        return Place(out point, out normal);
    }

    protected override void Window(int id)
    {
        MenuHelper.Label(Status);
        Scroll = GUILayout.BeginScrollView(Scroll, GUILayout.MaxHeight(340));
        Panel();
        GUILayout.EndScrollView();
        GUI.DragWindow();
    }

    protected bool Button(string label) => MenuHelper.Button(label);
    protected void Text(string label) => MenuHelper.Label(label);
    protected float Slider(string label, float value, float min, float max)
    {
        Text(label + ": " + value.ToString("F2"));
        return MenuHelper.Slider(value, min, max);
    }

    protected bool Edge(bool value) => CreativeTools.Pressed(value, ref secondary);
    internal static bool Owned(Transform target)
    {
        for (var t = target; t != null; t = t.parent)
            if (t.name.StartsWith("ChudOS", StringComparison.Ordinal))
                return true;
        return false;
    }

    protected static Vector3 V(float[] values) => CreativeTools.Vector(values, Vector3.zero);
    protected static bool Consent(VRRig rig, string key) => rig.Creator != null && Photon.Pun.PhotonNetwork.CurrentRoom?.GetPlayer(rig.Creator.ActorNumber)?.CustomProperties.TryGetValue(key, out var value) == true && Equals(value, true);
    protected static float[] Values(Vector3 p) => new[]
    {
        p.x,
        p.y,
        p.z
    };
    protected override void Cleanup()
    {
        if (PointerModes.Contains(Mode))
            GunLib.Hide();
        base.Cleanup();
    }
}
