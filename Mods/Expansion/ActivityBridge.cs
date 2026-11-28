// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Libraries;
using ChudOS.Libraries.Notifications;
using GorillaLocomotion;
using UnityEngine;
namespace ChudOS.Mods.Expansion;
internal static class Beta4ActivityBridge
{
    internal static TMPro.TMP_FontAsset activeFont => TMPro.TMP_Settings.defaultFontAsset;
    internal static bool rightJoystickClick => InputLib.RightJoystickClick;
    internal static void TeleportPlayer(Vector3 point, bool unused) => PortTools.Teleport(point);
    internal static bool leftGrab => InputLib.LeftGrab;
    internal static bool rightGrab => InputLib.RightGrab;
    internal static bool rightPrimary => InputLib.RightControllerAButton;
    internal static bool rightSecondary => InputLib.RightControllerBButton;
    internal static bool leftPrimary => InputLib.LeftControllerXButton;
    internal static bool leftSecondary => InputLib.LeftControllerYButton;
    internal static float leftTrigger => InputLib.LeftTrigger ? 1f : 0f;
    internal static float rightTrigger => InputLib.RightTrigger ? 1f : 0f;
    internal static int NoInvisLayerMask() => GTPlayer.Instance.locomotionEnabledLayers;
    internal static void TeleportPlayer(Vector3 point) => PortTools.Teleport(point);
    internal static void Notice(string text, int milliseconds = 3000) => NotifyLib.MessageToast(text, milliseconds);
    internal static void Achievement(string text) => Notice(text);
    private static Mesh? star;
    internal static Mesh Star
    {
        get
        {
            if (star != null) return star;
            var vertices = new Vector3[11]; var triangles = new int[60];
            for (int i = 0; i < 10; i++)
            {
                float angle = i * Mathf.PI / 5f;
                float radius = i % 2 == 0 ? 0.5f : 0.22f;
                vertices[i + 1] = new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0);
                int a = i * 6, next = (i + 1) % 10 + 1;
                triangles[a] = triangles[a + 3] = 0; triangles[a + 1] = triangles[a + 5] = i + 1; triangles[a + 2] = triangles[a + 4] = next;
            }
            star = new Mesh { name = "ChudOS Activity Star", vertices = vertices, triangles = triangles }; star.RecalculateNormals(); star.RecalculateBounds(); return star;
        }
    }
}
internal static class Beta4ActivityExtras
{
    internal static Rigidbody Body => GorillaTagger.Instance.rigidbody;
    internal static Vector3 BodyPosition => GorillaTagger.Instance.bodyCollider.transform.position;
    private static int groundFrame = -1;
    private static bool grounded;
    internal static bool Grounded()
    {
        if (groundFrame != Time.frameCount) { groundFrame = Time.frameCount; grounded = Physics.Raycast(BodyPosition, Vector3.down, 0.65f * GTPlayer.Instance.scale, GTPlayer.Instance.locomotionEnabledLayers, QueryTriggerInteraction.Ignore); }
        return grounded;
    }
    internal static Material Glow(Color color) => new(Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color")) { color = color };
    internal static GameObject Primitive(PrimitiveType type, Color color, Vector3 scale)
    {
        var obj = GameObject.CreatePrimitive(type); obj.name = "ChudOS Activity"; obj.layer = 2;
        var collider = obj.GetComponent<Collider>(); collider.enabled = false; UnityEngine.Object.Destroy(collider);
        obj.transform.localScale = scale; obj.GetComponent<Renderer>().sharedMaterial = Glow(color); return obj;
    }
    internal static void Clear(ref GameObject obj)
    {
        if (obj != null) { var renderer = obj.GetComponent<Renderer>(); if (renderer != null) UnityEngine.Object.Destroy(renderer.sharedMaterial); UnityEngine.Object.Destroy(obj); }
        obj = null!;
    }
}

internal static class Beta4TextExtensions
{
    internal static void SafeSetText(this TMPro.TMP_Text text, string value) { if (text != null && text.text != value) text.text = value; }
    internal static void SafeSetFont(this TMPro.TMP_Text text, TMPro.TMP_FontAsset font) { if (text != null && font != null && text.font != font) text.font = font; }
}
