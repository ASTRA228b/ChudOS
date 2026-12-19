// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
using System.IO;
using BepInEx.Bootstrap;
using ChudOS.Core.AGUI.GUIHelpers;
using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Stuff;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using UnityEngine.SceneManagement;
using Hashtable = ExitGames.Client.Photon.Hashtable;
namespace ChudOS.Mods.Expansion;
internal sealed class Beta4Dashboard : ExpansionWindowFeature
{
    private readonly Queue<string> history = new();
    private readonly HashSet<string> enabledBefore = new();
    private readonly HashSet<int> actors = new();
    private readonly List<string> rows = new();
    private readonly Dictionary<int, Transform> waypoints = new();
    private string search = "", selectedCategory = "All";
    private Vector2 scroll;
    private float nextPoll;
    private int previousMaster = -1, samples;
    private float averagePing, jitter;
    private bool wheelHeld;
    private int wheelChoice;
    private readonly List<ButtonManager.ButtonData> wheel = new();
    private Transform? wheelLabel;
    protected override void Setup()
    {
        OpenWindow(872000 + Array.IndexOf(Modes, Mode), Mode);
        foreach (string name in ButtonManager.GetEnabledNames()) enabledBefore.Add(name);
        ButtonManager.OnEnabledModsChanged += ModsChanged;
        if (Mode == "Quick Favorites Wheel") wheelLabel = Label("", CreativeTools.Head.position).transform;
    }
    private void Log(string text)
    {
        if (history.Count == 64) history.Dequeue();
        history.Enqueue(DateTime.Now.ToString("HH:mm:ss") + " " + text);
    }
    private void ModsChanged()
    {
        var now = new HashSet<string>(ButtonManager.GetEnabledNames());
        foreach (string name in now) if (!enabledBefore.Contains(name)) Log("ON: " + name);
        foreach (string name in enabledBefore) if (!now.Contains(name)) Log("OFF: " + name);
        enabledBefore.Clear(); enabledBefore.UnionWith(now);
    }
    protected override void Tick()
    {
        if (Mode == "Quick Favorites Wheel") Wheel();
        if (Time.unscaledTime < nextPoll) return;
        nextPoll = Time.unscaledTime + Beta4Preferences.DiagnosticInterval;
        rows.Clear();
        int ping = PhotonNetwork.IsConnected ? PhotonNetwork.GetPing() : 0;
        float prior = averagePing;
        averagePing += (ping - averagePing) / Mathf.Min(++samples, 30);
        jitter = Mathf.Lerp(jitter, Mathf.Abs(ping - prior), 0.2f);
        switch (Mode)
        {
            case "Session Dashboard":
                rows.Add($"ChudOS {ChudOS.Stuff.Constantss.DisplayVersion} | FPS {1f / Mathf.Max(Time.unscaledDeltaTime, 0.001f):F0}");
                rows.Add($"Ping {ping}ms | Enabled mods {enabledBefore.Count} | Managed memory {GC.GetTotalMemory(false) / 1048576} MB");
                break;
            case "Dependency Inspector":
            case "Mode Capability Panel":
                rows.Add("Game mode: " + (GorillaGameManager.instance?.GetType().Name ?? "not loaded"));
                rows.Add("Local tracking: " + CreativeTools.Ready);
                rows.Add("Room: " + PhotonNetwork.InRoom + " | Master: " + PhotonNetwork.IsMasterClient);
                rows.Add("Mutable builder table: " + BuilderBlockLib.TryGetTable(out _));
                rows.Add("Equipped gadgets: " + UnityEngine.Object.FindObjectsByType<SIGadget>(FindObjectsSortMode.None).Count(g => g.gameEntity != null && g.gameEntity.IsHeldOrSnappedByLocalPlayer));
                break;
            case "Zone Population Panel":
                foreach (var group in VRRigCache.ActiveRigs.Where(r => r != null && r.zoneEntity != null).GroupBy(r => r.zoneEntity.currentZone)) rows.Add(group.Key + ": " + group.Count());
                break;
            case "Host Migration History":
            case "Session Event Timeline":
                var current = PhotonNetwork.CurrentRoom;
                int master = current?.MasterClientId ?? -1;
                if (master != previousMaster) { Log("Host actor changed: " + master); previousMaster = master; }
                var present = current == null ? new HashSet<int>() : new HashSet<int>(current.Players.Keys);
                foreach (int actor in present) if (!actors.Contains(actor)) Log("Joined actor " + actor);
                foreach (int actor in actors) if (!present.Contains(actor)) Log("Left actor " + actor);
                actors.Clear(); actors.UnionWith(present);
                break;
            case "Connection Quality Monitor":
                rows.Add($"Ping: {ping}ms | Rolling mean: {averagePing:F0}ms | Jitter estimate: {jitter:F0}ms");
                rows.Add("Connection: " + PhotonNetwork.NetworkClientState);
                break;
            case "Map Loading Monitor":
                for (int i = 0; i < SceneManager.sceneCount; i++) { var scene = SceneManager.GetSceneAt(i); rows.Add(scene.name + " | " + (scene.isLoaded ? "loaded" : "loading")); }
                break;
            case "Elevator Arrival Alert":
                foreach (var elevator in UnityEngine.Object.FindObjectsByType<GRElevator>(FindObjectsSortMode.None))
                {
                    float distance = Vector3.Distance(elevator.transform.position, CreativeTools.Position);
                    rows.Add(elevator.name + " | " + distance.ToString("F1") + "m");
                    if (distance < 3f && !actors.Contains(elevator.GetInstanceID())) { Log("Elevator is nearby: " + elevator.name); CreativeTools.Notice("Elevator nearby."); actors.Add(elevator.GetInstanceID()); }
                    if (distance > 5f) actors.Remove(elevator.GetInstanceID());
                }
                break;
            case "ChudOS Ready Check":
                if (PhotonNetwork.CurrentRoom != null) foreach (var player in PhotonNetwork.CurrentRoom.Players.Values) rows.Add(player.NickName + ": " + (player.CustomProperties["chudos.ready.v1"] is true ? "ready" : "not ready"));
                break;
            case "Shared Waypoints": UpdateWaypoints(); break;
            case "Plugin Conflict Viewer":
                foreach (var plugin in Chainloader.PluginInfos.Values) rows.Add(plugin.Metadata.Name + " | " + plugin.Metadata.Version + " | " + plugin.Metadata.GUID);
                rows.Add("Loaded plugins are listed for review; none are disabled or removed.");
                break;
        }
    }
    private void Wheel()
    {
        bool held = InputLib.LeftJoystickClick;
        if (held && !wheelHeld) { wheel.Clear(); wheel.AddRange(MenuPreferences.Favorites.Where(b => b.Type == ButtonType.Toggle).Take(Beta4Preferences.WheelSlots)); }
        if (held && wheel.Count > 0)
        {
            Vector3 right = CreativeTools.Head.InverseTransformPoint(CreativeTools.Right.position);
            float angle = Mathf.Repeat(Mathf.Atan2(right.y, right.x) * Mathf.Rad2Deg + 360f, 360f);
            wheelChoice = Mathf.Clamp(Mathf.FloorToInt(angle / (360f / wheel.Count)), 0, wheel.Count - 1);
            if (wheelLabel != null) { wheelLabel.GetComponent<TextMesh>().text = wheel[wheelChoice].Name; wheelLabel.position = CreativeTools.Head.position + CreativeTools.Head.forward * 0.6f; wheelLabel.rotation = CreativeTools.Head.rotation; }
        }
        if (!held && wheelHeld && wheel.Count > 0) ButtonManager.Press(wheel[wheelChoice]);
        if (wheelLabel != null) wheelLabel.gameObject.SetActive(held);
        wheelHeld = held;
    }
    private void UpdateWaypoints()
    {
        var current = PhotonNetwork.CurrentRoom;
        foreach (int actor in waypoints.Keys.ToArray())
            if (current == null || !current.Players.TryGetValue(actor, out var peer) || peer.CustomProperties["chudos.waypoint.v1"] is not Vector3) { Destroy(waypoints[actor].gameObject); waypoints.Remove(actor); }
        if (current == null) return;
        foreach (var peer in current.Players.Values)
        {
            if (peer.CustomProperties["chudos.waypoint.v1"] is not Vector3 point || !ChudOS.Mods.Safety.NetworkSafety.Finite(point) || point.sqrMagnitude > 100000000f) continue;
            if (!waypoints.TryGetValue(peer.ActorNumber, out var marker)) { marker = CreativeTools.Marker("Shared Waypoint", 0.12f); waypoints.Add(peer.ActorNumber, marker); Objects.Add(marker.gameObject); }
            marker.position = point;
        }
    }
    protected override void Window(int id)
    {
        scroll = GUILayout.BeginScrollView(scroll);
        if (Mode is "Recent Mods" or "Local Mod Activity Log" or "Host Migration History" or "Session Event Timeline" or "Elevator Arrival Alert") foreach (string line in history.Reverse()) MenuHelper.Label(line);
        foreach (string line in rows) MenuHelper.Label(line);
        if (Mode is "Search Filters" or "Controls Cheat Sheet")
        {
            search = GUILayout.TextField(search, 80);
            GUILayout.BeginHorizontal();
            if (MenuHelper.Button("All")) selectedCategory = "All";
            if (MenuHelper.Button("Enabled")) selectedCategory = "Enabled";
            if (MenuHelper.Button("Favorites")) selectedCategory = "Favorites";
            GUILayout.EndHorizontal();
            foreach (var button in ButtonManager.Buttons.Where(b => b.Name.IndexOf(search, StringComparison.OrdinalIgnoreCase) >= 0 && (selectedCategory == "All" || selectedCategory == "Enabled" && b.Enabled || selectedCategory == "Favorites" && MenuPreferences.IsFavorite(b.Name))).Take(80))
            {
                MenuHelper.Label(button.Name + " | " + button.Attribute.Controls + " | " + button.Attribute.Description);
                if (Mode == "Search Filters" && MenuHelper.Button("Open / Toggle " + button.Name)) ButtonManager.Press(button);
            }
        }
        if (Mode == "Quick Favorites Wheel") MenuHelper.Label("Hold (LJ), move your right hand around the view, then release to toggle a favorite. Add favorites with grip + click or Shift + click.");
        if (Mode == "Whats New") MenuHelper.Label("Beta.4: categorized holdables, flags, opt-in model sharing, native gadget controls, builder tools, interactive toys and activities, diagnostics and workshops.");
        if (Mode == "Support Report Exporter" && MenuHelper.Button("Save Local Support Report"))
        {
            string path = Path.Combine(FileManager.RootFolder, "SupportReport.json");
            File.WriteAllText(path, JsonConvert.SerializeObject(new { version = ChudOS.Stuff.Constantss.Build, game = Application.version, fps = 1f / Mathf.Max(Time.unscaledDeltaTime, 0.001f), plugins = Chainloader.PluginInfos.Values.Select(p => new { p.Metadata.Name, version = p.Metadata.Version.ToString() }), enabled = enabledBefore.ToArray() }, Formatting.Indented));
            CreativeTools.Notice("Saved " + path);
        }
        if (Mode == "ChudOS Ready Check" && PhotonNetwork.InRoom && MenuHelper.Button("Toggle My Ready State")) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { ["chudos.ready.v1"] = PhotonNetwork.LocalPlayer.CustomProperties["chudos.ready.v1"] is not true });
        if (Mode == "Shared Waypoints" && PhotonNetwork.InRoom)
        {
            if (MenuHelper.Button("Share Right-Hand Position")) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { ["chudos.waypoint.v1"] = CreativeTools.Right.position });
            if (MenuHelper.Button("Clear My Waypoint")) PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { ["chudos.waypoint.v1"] = null });
        }
        GUILayout.EndScrollView(); GUI.DragWindow();
    }
    protected override void Cleanup()
    {
        ButtonManager.OnEnabledModsChanged -= ModsChanged;
        if (PhotonNetwork.InRoom && Mode == "Shared Waypoints") PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { ["chudos.waypoint.v1"] = null });
        if (PhotonNetwork.InRoom && Mode == "ChudOS Ready Check") PhotonNetwork.LocalPlayer.SetCustomProperties(new Hashtable { ["chudos.ready.v1"] = false });
        base.Cleanup();
    }
    private static readonly string[] Modes = { "Recent Mods", "Quick Favorites Wheel", "Dependency Inspector", "Local Mod Activity Log", "Session Dashboard", "Whats New", "Search Filters", "Controls Cheat Sheet", "Support Report Exporter", "Plugin Conflict Viewer", "Zone Population Panel", "Mode Capability Panel", "Host Migration History", "Session Event Timeline", "Connection Quality Monitor", "Elevator Arrival Alert", "Map Loading Monitor", "ChudOS Ready Check", "Shared Waypoints" };
    [MenuButton("Recent Mods", ButtonType.Toggle, Category = "Main", Order = 1300, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start0() => Enable<Beta4Dashboard>("Recent Mods");
    [MenuDisable("Recent Mods")]
    public static void Stop0() => Disable("Recent Mods");
    [MenuButton("Quick Favorites Wheel", ButtonType.Toggle, Category = "Main", Order = 1301, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start1() => Enable<Beta4Dashboard>("Quick Favorites Wheel");
    [MenuDisable("Quick Favorites Wheel")]
    public static void Stop1() => Disable("Quick Favorites Wheel");
    [MenuButton("Dependency Inspector", ButtonType.Toggle, Category = "Main", Order = 1302, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start2() => Enable<Beta4Dashboard>("Dependency Inspector");
    [MenuDisable("Dependency Inspector")]
    public static void Stop2() => Disable("Dependency Inspector");
    [MenuButton("Local Mod Activity Log", ButtonType.Toggle, Category = "Main", Order = 1303, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start3() => Enable<Beta4Dashboard>("Local Mod Activity Log");
    [MenuDisable("Local Mod Activity Log")]
    public static void Stop3() => Disable("Local Mod Activity Log");
    [MenuButton("Session Dashboard", ButtonType.Toggle, Category = "Main", Order = 1304, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start4() => Enable<Beta4Dashboard>("Session Dashboard");
    [MenuDisable("Session Dashboard")]
    public static void Stop4() => Disable("Session Dashboard");
    [MenuButton("Whats New", ButtonType.Toggle, Category = "Main", Order = 1305, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start5() => Enable<Beta4Dashboard>("Whats New");
    [MenuDisable("Whats New")]
    public static void Stop5() => Disable("Whats New");
    [MenuButton("Search Filters", ButtonType.Toggle, Category = "Main", Order = 1306, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start6() => Enable<Beta4Dashboard>("Search Filters");
    [MenuDisable("Search Filters")]
    public static void Stop6() => Disable("Search Filters");
    [MenuButton("Controls Cheat Sheet", ButtonType.Toggle, Category = "Main", Order = 1307, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start7() => Enable<Beta4Dashboard>("Controls Cheat Sheet");
    [MenuDisable("Controls Cheat Sheet")]
    public static void Stop7() => Disable("Controls Cheat Sheet");
    [MenuButton("Support Report Exporter", ButtonType.Toggle, Category = "Main", Order = 1308, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start8() => Enable<Beta4Dashboard>("Support Report Exporter");
    [MenuDisable("Support Report Exporter")]
    public static void Stop8() => Disable("Support Report Exporter");
    [MenuButton("Plugin Conflict Viewer", ButtonType.Toggle, Category = "Main", Order = 1309, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start9() => Enable<Beta4Dashboard>("Plugin Conflict Viewer");
    [MenuDisable("Plugin Conflict Viewer")]
    public static void Stop9() => Disable("Plugin Conflict Viewer");
    [MenuButton("Zone Population Panel", ButtonType.Toggle, Category = "Room", Order = 1310, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start10() => Enable<Beta4Dashboard>("Zone Population Panel");
    [MenuDisable("Zone Population Panel")]
    public static void Stop10() => Disable("Zone Population Panel");
    [MenuButton("Mode Capability Panel", ButtonType.Toggle, Category = "Room", Order = 1311, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start11() => Enable<Beta4Dashboard>("Mode Capability Panel");
    [MenuDisable("Mode Capability Panel")]
    public static void Stop11() => Disable("Mode Capability Panel");
    [MenuButton("Host Migration History", ButtonType.Toggle, Category = "Room", Order = 1312, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start12() => Enable<Beta4Dashboard>("Host Migration History");
    [MenuDisable("Host Migration History")]
    public static void Stop12() => Disable("Host Migration History");
    [MenuButton("Session Event Timeline", ButtonType.Toggle, Category = "Room", Order = 1313, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start13() => Enable<Beta4Dashboard>("Session Event Timeline");
    [MenuDisable("Session Event Timeline")]
    public static void Stop13() => Disable("Session Event Timeline");
    [MenuButton("Connection Quality Monitor", ButtonType.Toggle, Category = "Room", Order = 1314, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start14() => Enable<Beta4Dashboard>("Connection Quality Monitor");
    [MenuDisable("Connection Quality Monitor")]
    public static void Stop14() => Disable("Connection Quality Monitor");
    [MenuButton("Elevator Arrival Alert", ButtonType.Toggle, Category = "Room", Order = 1315, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start15() => Enable<Beta4Dashboard>("Elevator Arrival Alert");
    [MenuDisable("Elevator Arrival Alert")]
    public static void Stop15() => Disable("Elevator Arrival Alert");
    [MenuButton("Map Loading Monitor", ButtonType.Toggle, Category = "Room", Order = 1316, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start16() => Enable<Beta4Dashboard>("Map Loading Monitor");
    [MenuDisable("Map Loading Monitor")]
    public static void Stop16() => Disable("Map Loading Monitor");
    [MenuButton("ChudOS Ready Check", ButtonType.Toggle, Category = "Room", Order = 1317, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start17() => Enable<Beta4Dashboard>("ChudOS Ready Check");
    [MenuDisable("ChudOS Ready Check")]
    public static void Stop17() => Disable("ChudOS Ready Check");
    [MenuButton("Shared Waypoints", ButtonType.Toggle, Category = "Room", Order = 1318, runOption = RunOption.Once, Description = "Local dashboard and tools; network actions are explicitly selected in the window.")]
    public static void Start18() => Enable<Beta4Dashboard>("Shared Waypoints");
    [MenuDisable("Shared Waypoints")]
    public static void Stop18() => Disable("Shared Waypoints");
}
