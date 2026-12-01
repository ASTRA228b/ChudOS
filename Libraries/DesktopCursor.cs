// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using UnityEngine;
using UnityEngine.InputSystem;

namespace AstraCompanions;

internal static class DesktopCursor
{
    private const string Key = "Astra.Companions.DesktopCursor.v1";
    private static readonly object Owner = new();
    private static bool owned;
    internal static void Tick(bool visible)
    {
        if (!visible && !owned) return;
        var state = AppDomain.CurrentDomain.GetData(Key) as object[];
        if (visible && Application.isFocused)
        {
            if (!owned)
            {
                if (state == null || ((HashSet<object>)state[0]).Count == 0)
                {
                    state = new object[] { new HashSet<object>(), (int)Cursor.lockState, Cursor.visible };
                    AppDomain.CurrentDomain.SetData(Key, state);
                }
                ((HashSet<object>)state[0]).Add(Owner); owned = true;
            }
            if (Mouse.current?.rightButton.isPressed != true)
            {
                if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
                if (!Cursor.visible) Cursor.visible = true;
            }
            return;
        }
        if (!owned || state == null) return;
        var owners = (HashSet<object>)state[0]; owners.Remove(Owner); owned = false;
        if (owners.Count == 0 && Cursor.lockState == CursorLockMode.None) { Cursor.lockState = (CursorLockMode)(int)state[1]; Cursor.visible = (bool)state[2]; }
    }
}
