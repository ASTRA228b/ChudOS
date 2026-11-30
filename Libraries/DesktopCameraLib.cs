// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;

namespace ChudOS.Libraries;

internal static class DesktopCameraLib
{
    private static Camera? cached;
    private static float nextScan;
    internal static Camera? Get()
    {
        if (Time.unscaledTime < nextScan) return cached != null && cached.isActiveAndEnabled ? cached : null;
        nextScan = Time.unscaledTime + 1;
        GameObject shoulder = GameObject.Find("Player Objects/Third Person Camera/Shoulder Camera");
        cached = shoulder != null ? shoulder.GetComponent<Camera>() : null;
        if (cached == null || !cached.isActiveAndEnabled) cached = Camera.main;
        return cached;
    }
}
