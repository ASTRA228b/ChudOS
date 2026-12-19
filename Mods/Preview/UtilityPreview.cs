// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using UnityEngine;

namespace ChudOS.Mods.Preview;
internal static class PreviewPrivacy
{
    internal static bool Enabled;
    private static float next;
    private static readonly List<(string from, string to)> aliases = new();
    private static readonly Dictionary<string, string> cache = new(StringComparer.Ordinal);
    internal static string Filter(string text)
    {
        if (!Enabled || text.Length == 0)
            return text;
        if (Time.unscaledTime > next)
        {
            next = Time.unscaledTime + 2;
            var current = new List<(string from, string to)>();
            if (Photon.Pun.PhotonNetwork.InRoom)
            {
                var room = Photon.Pun.PhotonNetwork.CurrentRoom;
                current.Add((room.Name, "[room]"));
                foreach (var peer in room.Players.Values.Take(64))
                    if (!string.IsNullOrEmpty(peer.NickName))
                        current.Add((peer.NickName, "Player " + peer.ActorNumber));
            }

            var sorted = current.OrderByDescending(a => a.from.Length).ThenBy(a => a.from, StringComparer.Ordinal).ToList();
            if (!aliases.SequenceEqual(sorted))
            {
                aliases.Clear();
                aliases.AddRange(sorted);
                cache.Clear();
            }
        }

        if (cache.TryGetValue(text, out var cached))
            return cached;
        var result = new System.Text.StringBuilder(text.Length);
        int at = 0;
        while (at < text.Length)
        {
            bool matched = false;
            foreach (var alias in aliases)
            {
                int end = at + alias.from.Length;
                if (alias.from.Length == 0 || end > text.Length || at > 0 && Word(text[at - 1]) || end < text.Length && Word(text[end]) || string.CompareOrdinal(text, at, alias.from, 0, alias.from.Length) != 0)
                    continue;
                result.Append(alias.to);
                at = end;
                matched = true;
                break;
            }

            if (!matched)
                result.Append(text[at++]);
        }

        string output = result.ToString();
        if (cache.Count < 256)
            cache[text] = output;
        return output;
    }

    private static bool Word(char value) => char.IsLetterOrDigit(value) || value == '_';
    internal static void Invalidate()
    {
        next = 0;
        cache.Clear();
    }
}

internal sealed partial class UtilityPreview : PreviewFeature
{
    private readonly List<float> before = new(), after = new();
    private ButtonManager.ButtonData? candidate;
    private float stageUntil;
    private int stage;
    private string search = "";
    private bool original;
    private readonly Dictionary<TextMesh, (string original, string applied)> labels = new();
    private float scanLabels;
    protected override bool PersistAcrossSession => Mode == "Streamer Privacy Mode";

    protected override void SessionChanged()
    {
        PreviewPrivacy.Invalidate();
        labels.Clear();
        scanLabels = 0;
    }

    protected override void Setup()
    {
        Open();
        if (Mode == "Streamer Privacy Mode")
            PreviewPrivacy.Enabled = true;
    }

    protected override void Tick()
    {
        if (Mode == "Streamer Privacy Mode" && Time.unscaledTime > scanLabels)
        {
            scanLabels = Time.unscaledTime + 1;
            foreach (var label in UnityEngine.Object.FindObjectsByType<TextMesh>(FindObjectsSortMode.None))
            {
                if (label == null || labels.Count >= 256)
                    continue;
                bool owned = false;
                for (var t = label.transform; t != null; t = t.parent)
                    if (t.name.StartsWith("ChudOS", StringComparison.Ordinal))
                    {
                        owned = true;
                        break;
                    }

                if (!owned)
                    continue;
                string current = label.text, source = labels.TryGetValue(label, out var old) && current == old.applied ? old.original : current;
                string masked = PreviewPrivacy.Filter(source);
                if (masked != current)
                    label.text = masked;
                labels[label] = (source, masked);
            }
        }

        if (stage == 0)
            return;
        if (Photon.Pun.PhotonNetwork.InRoom)
        {
            Finish();
            Status = "Benchmark stopped: offline only";
            return;
        }

        if (stage == 1)
        {
            if (before.Count < 4096)
                before.Add(Time.unscaledDeltaTime * 1000);
        }
        else
        {
            if (after.Count < 4096)
                after.Add(Time.unscaledDeltaTime * 1000);
        }

        if (Time.unscaledTime < stageUntil)
            return;
        if (stage == 1 && candidate != null)
        {
            stage = 2;
            stageUntil = Time.unscaledTime + 4;
            ButtonManager.SetEnabled(candidate, true);
        }
        else
        {
            Finish();
            Status = "Frame mean baseline " + Mean(before).ToString("F2") + "ms / enabled " + Mean(after).ToString("F2") + "ms. Whole-frame estimate, not isolated mod CPU.";
        }
    }

    private static double Mean(List<float> values) => values.Count == 0 ? 0 : values.Average();
    private void Finish()
    {
        if (candidate != null && stage != 0)
            ButtonManager.SetEnabled(candidate, original);
        stage = 0;
    }

    protected override void Panel()
    {
        if (Mode == "Streamer Privacy Mode")
        {
            Text("Masks names and room codes in MenuHelper and ChudOS-owned TextMesh labels. Third-party UI and existing exported files are outside its scope.");
            return;
        }

        search = GUILayout.TextField(search, 60);
        if (Mode == "Local Mod Benchmark Runner")
        {
            Text("Offline, stopped movement, consistent scene. Four seconds baseline + four enabled. Only local visual preview tools are eligible.");
            foreach (var b in ButtonManager.Buttons.Where(b => b.Category == "Visuals" && b.Run.Method.DeclaringType == typeof(ViewPreview) && b.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0).ToArray())
                if (Button("Benchmark " + b.Name) && stage == 0 && !Photon.Pun.PhotonNetwork.InRoom)
                {
                    candidate = b;
                    original = b.Enabled;
                    ButtonManager.SetEnabled(b, false);
                    before.Clear();
                    after.Clear();
                    stage = 1;
                    stageUntil = Time.unscaledTime + 4;
                }

            if (Button("Cancel and restore"))
                Finish();
            return;
        }

        var groups = ButtonManager.Buttons.Where(b => b.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 && b.Category != "Settings").GroupBy(b => b.Run.Method.DeclaringType).Take(32);
        foreach (var group in groups)
        {
            Text("Runtime owner: " + group.Key?.Name);
            foreach (var b in group.Take(16))
                Text("  " + b.Name + " -> " + b.Run.Method.Name);
            if (group.Key != null)
                foreach (var field in group.Key.GetFields(System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public).Take(16))
                    Text((field.IsStatic ? "Shared: " : "Instance: ") + field.Name + " -> " + field.FieldType.Name);
        }

        Text("Edges show actual feature runtime owners and their declared shared / instance state types, rather than installed assemblies.");
    }

    protected override void Cleanup()
    {
        Finish();
        if (Mode == "Streamer Privacy Mode")
        {
            PreviewPrivacy.Enabled = false;
            foreach (var entry in labels)
                if (entry.Key != null && entry.Key.text == entry.Value.applied)
                    entry.Key.text = entry.Value.original;
            labels.Clear();
        }

        base.Cleanup();
    }
}
