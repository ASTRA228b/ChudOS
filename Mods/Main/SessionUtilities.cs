// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using UnityEngine;
namespace ChudOS.Mods.Main;

internal sealed class SessionUtilities : ExpansionWindowFeature
{
    private readonly List<string> entries = new();
    private readonly bool[] inputs = new bool[10];
    private readonly List<ButtonManager.ButtonData> timed = new();
    private string note = "", status = "";
    private bool armed;
    private float minutes = 5f, deadline;
    protected override void Setup()
    {
        OpenWindow(894500 + Array.IndexOf(Modes, Mode), Mode);
        string path = Path.Combine(FileManager.RootFolder, "Notepad.txt");
        if (Mode == "In-Game Notepad" && File.Exists(path))
        { var info = new FileInfo(path); if (info.Length <= 65536) note = File.ReadAllText(path); }
    }
    protected override void Tick()
    {
        if (Mode == "Input Event Recorder" && ControllerInputPoller.instance != null)
            for (int i = 0; i < inputs.Length; i++)
            {
                bool held = ModInput.Held(i);
                if (held == inputs[i]) continue;
                inputs[i] = held;
                if (entries.Count >= 100) entries.RemoveAt(0);
                entries.Add(Time.unscaledTime.ToString("F2") + " " + Names[i] + (held ? " down" : " up"));
            }
        if (!armed || Time.unscaledTime < deadline) return;
        armed = false;
        if (Mode == "Timed Mod Sessions")
        {
            foreach (var button in timed) if (button.Enabled) ButtonManager.SetEnabled(button, false);
            timed.Clear(); status = "The selected mod session ended.";
        }
        else { status = "Reminder: " + note; CreativeTools.Notice(status); }
    }
    protected override void Window(int id)
    {
        switch (Mode)
        {
            case "In-Game Notepad":
                note = GUILayout.TextArea(note, GUILayout.Height(180));
                if (note.Length > 16000) note = note.Substring(0, 16000);
                if (MenuHelper.Button("Save Note")) { Directory.CreateDirectory(FileManager.RootFolder); File.WriteAllText(Path.Combine(FileManager.RootFolder, "Notepad.txt"), note); status = "Saved locally."; }
                break;
            case "Input Event Recorder":
                foreach (string row in entries.Skip(Mathf.Max(0, entries.Count - 12))) MenuHelper.Label(row);
                if (MenuHelper.Button("Clear")) entries.Clear();
                if (MenuHelper.Button("Export")) { Directory.CreateDirectory(FileManager.RootFolder); File.WriteAllLines(Path.Combine(FileManager.RootFolder, "InputEvents.txt"), entries); status = "Exported locally."; }
                break;
            default:
                if (Mode == "Task Reminders") note = GUILayout.TextField(note, 160);
                minutes = MenuHelper.Slider(minutes, 1f, 120f); MenuHelper.Label(minutes.ToString("F0") + " minutes");
                if (MenuHelper.Button(armed ? "Restart Timer" : "Start Timer"))
                {
                    if (Mode == "Timed Mod Sessions")
                    {
                        timed.Clear(); timed.AddRange(ButtonManager.Buttons.Where(b => b.Enabled && b.Type == ButtonType.Toggle && b.Category != "Settings" && b.Name != Mode));
                        status = timed.Count + " currently enabled mods captured.";
                    }
                    deadline = Time.unscaledTime + minutes * 60f; armed = true;
                }
                if (armed) { MenuHelper.Label("Remaining: " + Mathf.CeilToInt(deadline - Time.unscaledTime) + " s"); if (MenuHelper.Button("Cancel")) { armed = false; timed.Clear(); } }
                break;
        }
        MenuHelper.Label(status); GUI.DragWindow();
    }
    private static readonly string[] Names = { "RT", "LT", "RG", "LG", "A", "B", "X", "Y", "RJ", "LJ" };
    private static readonly string[] Modes = { "In-Game Notepad", "Task Reminders", "Timed Mod Sessions", "Input Event Recorder" };
    [MenuButton("In-Game Notepad", ButtonType.Toggle, Category = "Main", Order = 3600, runOption = RunOption.Once, Description = "A local note editor with explicit save; never uploads notes.")]
    public static void StartNotes() => Enable<SessionUtilities>("In-Game Notepad");
    [MenuDisable("In-Game Notepad")] public static void StopNotes() => Disable("In-Game Notepad");
    [MenuButton("Task Reminders", ButtonType.Toggle, Category = "Main", Order = 3601, runOption = RunOption.Once, Description = "Schedule a custom one-shot reminder while this mod remains enabled.")]
    public static void StartReminder() => Enable<SessionUtilities>("Task Reminders");
    [MenuDisable("Task Reminders")] public static void StopReminder() => Disable("Task Reminders");
    [MenuButton("Timed Mod Sessions", ButtonType.Toggle, Category = "Main", Order = 3602, runOption = RunOption.Once, Description = "Capture currently enabled mods and turn those mods off when the timer expires.")]
    public static void StartTimed() => Enable<SessionUtilities>("Timed Mod Sessions");
    [MenuDisable("Timed Mod Sessions")] public static void StopTimed() => Disable("Timed Mod Sessions");
    [MenuButton("Input Event Recorder", ButtonType.Toggle, Category = "Main", Order = 3603, runOption = RunOption.Once, Description = "Bounded local log of controller button transitions, with explicit export.")]
    public static void StartInputs() => Enable<SessionUtilities>("Input Event Recorder");
    [MenuDisable("Input Event Recorder")] public static void StopInputs() => Disable("Input Event Recorder");
}
