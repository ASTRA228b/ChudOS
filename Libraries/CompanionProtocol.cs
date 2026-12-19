// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System;
using System.Text;
namespace ChudOS.Libraries;

internal static class CompanionProtocol
{
    internal static bool Newer(int incoming, int previous) => unchecked((uint)(incoming - previous)) is > 0 and < 0x80000000u;
    internal static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    internal static string Text(string? value, int limit)
    {
        if (value == null || limit <= 0) return "";
        var text = new StringBuilder(Math.Min(value.Length, limit));
        bool tag = false;
        foreach (char c in value)
        {
            if (c == '<') { tag = true; continue; }
            if (c == '>') { tag = false; continue; }
            if (tag || char.IsControl(c)) continue;
            text.Append(c);
            if (text.Length == limit) break;
        }
        return text.ToString();
    }
    internal static bool Pose(float[]? pose, float distance)
    {
        if (pose == null || pose.Length != 9) return false;
        for (int i = 0; i < 9; i++)
            if (!Finite(pose[i]) || Math.Abs(pose[i]) > (i < 3 ? distance : i < 6 ? 720f : 4f) || i >= 6 && pose[i] <= 0f) return false;
        return true;
    }
    internal static bool Page(string? category, string[]? buttons, int mask)
    {
        if (category == null || category.Length > 48 || buttons == null || buttons.Length > 8 || mask < 0 || mask > 255) return false;
        foreach (string? name in buttons) if (name == null || name.Length > 48) return false;
        return true;
    }
}
