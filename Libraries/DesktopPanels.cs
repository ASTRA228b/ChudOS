// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
namespace AstraCompanions;

internal static class DesktopPanels
{
    private const string Key = "Astra.Companions.DesktopPanels.v1";
    private static readonly Dictionary<string, Func<bool>> Entries = Shared();
    private static Dictionary<string, Func<bool>> Shared()
    {
        if (AppDomain.CurrentDomain.GetData(Key) is Dictionary<string, Func<bool>> entries) return entries;
        var created = new Dictionary<string, Func<bool>>(); AppDomain.CurrentDomain.SetData(Key, created); return created;
    }
    internal static void Register(string name, Func<bool> visible) => Entries[name] = visible;
    internal static void Remove(string name) => Entries.Remove(name);
    internal static bool Visible(string name) => Entries.TryGetValue(name, out var visible) && visible();
}
