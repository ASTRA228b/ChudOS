// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace AstraCompanions;

internal static class WandButtons
{
    private const string Key = "Astra.Companions.WandButtons.v1";
    private static readonly Dictionary<string, bool> Entries = Shared();
    private static Dictionary<string, bool> Shared()
    {
        if (AppDomain.CurrentDomain.GetData(Key) is Dictionary<string, bool> entries) return entries;
        var created = new Dictionary<string, bool>(); AppDomain.CurrentDomain.SetData(Key, created); return created;
    }
    internal static bool Enabled { get { foreach (bool enabled in Entries.Values) if (enabled) return true; return false; } }
    internal static void Set(string name, bool value) => Entries[name] = value;
    internal static void Remove(string name) => Entries.Remove(name);
}

internal sealed class FaceButtonGate
{
    private bool armed;
    private int source = -1;
    internal void Reset() { source = -1; armed = false; }
    internal bool Tick(bool held, bool ready, int input)
    {
        if (!ready || source != input) { source = input; armed = false; }
        if (!ready) return false;
        if (!held) { armed = true; return false; }
        if (!armed) return false;
        armed = false; return true;
    }
}
