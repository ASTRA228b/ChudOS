// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using ChudOS.Core.Managers;
using UnityEngine;

namespace ChudOS.Core;

public sealed partial class Main
{
    private static readonly System.Collections.Generic.List<MenuButtonCollider> DesktopButtons = new();
    public static bool DesktopCaptured { get; private set; }
    public static void SetDesktopCapture(bool value) => DesktopCaptured = value;
    public static bool DesktopPress(Ray ray)
    {
        if (!Application.isFocused || !IsMenuOpen || MenuMain == null) return false;
        Physics.SyncTransforms();
        DesktopButtons.Clear(); MenuMain.GetComponentsInChildren(false, DesktopButtons);
        MenuButtonCollider? selected = null;
        float distance = float.PositiveInfinity;
        foreach (var button in DesktopButtons)
        {
            if (button == null || !button.isActiveAndEnabled) continue;
            var collider = button.GetComponent<Collider>();
            if (collider == null || !collider.Raycast(ray, out var hit, 5) || hit.distance >= distance) continue;
            selected = button; distance = hit.distance;
        }
        if (selected == null) return false;
        selected.Press(); return true;
    }
}
