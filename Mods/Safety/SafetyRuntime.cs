// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra
//
// This file is part of ChudOS.
// ChudOS is free software: you can redistribute it and/or modify it
// under the terms of the GNU General Public License version 3,
// as published by the Free Software Foundation.
//
// ChudOS is distributed in the hope that it will be useful,
// but WITHOUT ANY WARRANTY; without even the implied warranty of
// MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
// GNU General Public License for more details.
//
// You should have received a copy of the GNU General Public License
// along with ChudOS. If not, see <https://www.gnu.org/licenses/>.

using BepInEx;
using ChudOS.Libraries;
using GorillaTagScripts;
using HarmonyLib;
using Photon.Pun;
using UnityEngine;

namespace ChudOS.Mods.Safety;

internal static class SafetyRuntime
{
    private const string ModeSelectorPath = "Environment Objects/LocalObjects_Prefab/TreeRoom/TreeRoomInteractables/UI/ModeSelector_Group";
    private static GameObject? Selector;
    private static bool SavedSelectorVisible;
    private static bool SelectorSaved;
    private static float NextSelectorLookup;
    private static float LastNicknameAlert;
    private static string LastWarnedName = "";
    private static bool WasInRoom;
    private static float NextGC;
    private static float NextAlertScan;
    private static float LastReportNotify;
    private static float NextZoneScan;
    private static readonly Dictionary<Transform, GameObject> ReportZones = new();
    private static readonly List<GorillaPlayerScoreboardLine> ReportLines = new();
    private static readonly HashSet<Transform> VisibleReportButtons = new();
    private static readonly List<Transform> StaleReportButtons = new();
    private static float NextReportLookup;
    private static object? ReportRoom;
    private static float ReportDistance = 0.35f;
    private static float NextRPCFlush;
    private static float NextLurkerScan;
    private static bool PowerFrozen;
    private static bool RigEnabledBeforeFreeze;
    private static Vector3 FrozenPosition;
    private static bool OverlaySaved;
    private static bool PreviousOverlay;

    public static void FakePowerOff()
    {
        if (GorillaTagger.Instance == null || GorillaTagger.Instance.rigidbody == null || VRRig.LocalRig == null) return;
        Rigidbody rb = GorillaTagger.Instance.rigidbody;
        bool pressed = ControllerInputPoller.instance != null && InputLib.LeftJoystickClick;
        if (!pressed) { RestoreFakePowerOff(); return; }
        if (!PowerFrozen)
        {
            FrozenPosition = rb.position;
            RigEnabledBeforeFreeze = VRRig.LocalRig.enabled;
            PowerFrozen = true;
        }
        rb.position = FrozenPosition;
        rb.linearVelocity = Vector3.zero;
        VRRig.LocalRig.enabled = false;
    }

    public static void RestoreFakePowerOff()
    {
        if (!PowerFrozen) return;
        if (VRRig.LocalRig != null) VRRig.LocalRig.enabled = RigEnabledBeforeFreeze;
        PowerFrozen = false;
    }

    public static void FakeReportOverlay()
    {
        GorillaLocomotion.GTPlayer? player = GorillaLocomotion.GTPlayer.Instance;
        if (player == null || ControllerInputPoller.instance == null) return;
        if (!OverlaySaved) { PreviousOverlay = player.inOverlay; OverlaySaved = true; }
        player.inOverlay = PreviousOverlay || InputLib.LeftControllerXButton;
    }

    public static void RestoreReportOverlay()
    {
        if (OverlaySaved && GorillaLocomotion.GTPlayer.Instance != null) GorillaLocomotion.GTPlayer.Instance.inOverlay = PreviousOverlay;
        OverlaySaved = false;
    }

    private static readonly Dictionary<LurkerGhost, bool> Lurkers = new();
    public static void AntiLurker()
    {
        if (Time.unscaledTime < NextLurkerScan) return;
        NextLurkerScan = Time.unscaledTime + 1f;
        PortTools.Register(RestoreLurkers);
        foreach (LurkerGhost lurker in UnityEngine.Object.FindObjectsByType<LurkerGhost>(FindObjectsSortMode.None))
        {
            if (lurker == null) continue;
            if (!Lurkers.ContainsKey(lurker)) Lurkers.Add(lurker, lurker.gameObject.activeSelf);
            lurker.gameObject.SetActive(false);
        }
    }

    public static void RestoreLurkers()
    {
        foreach (var pair in Lurkers) if (pair.Key != null) pair.Key.gameObject.SetActive(pair.Value);
        Lurkers.Clear();
        NextLurkerScan = 0f;
    }
    public static void ClearMyRPCs()
    {
        if (Time.unscaledTime < NextRPCFlush) { SafetyMods.Toast("RPC cleanup cooldown active."); return; }
        if (!PhotonNetwork.InRoom || PhotonNetwork.LocalPlayer == null) { SafetyMods.Toast("No room to clear RPCs from."); return; }
        if (!NetworkSafety.TryRPC()) { SafetyMods.Toast("RPC cleanup is temporarily limited."); return; }
        NextRPCFlush = Time.unscaledTime + 5f;
        PhotonNetwork.RemoveRPCs(PhotonNetwork.LocalPlayer);
        SafetyMods.Toast("Requested cleanup of local player's buffered RPCs.");
    }

    public static void FakeValveTracking()
    {
        if (ControllerInputPoller.instance == null || !InputLib.RightJoystickClick) return;
        if (VRRig.LocalRig == null || VRRig.LocalRig.head == null || VRRig.LocalRig.head.rigTarget == null) return;
        VRRig.LocalRig.head.rigTarget.transform.rotation = Quaternion.identity;
    }

    public static void HideModeSelector()
    {
        if (Selector == null && Time.unscaledTime >= NextSelectorLookup)
        {
            NextSelectorLookup = Time.unscaledTime + 1f;
            Selector = GameObject.Find(ModeSelectorPath);
        }
        if (Selector == null) return;
        if (!SelectorSaved) { SavedSelectorVisible = Selector.activeSelf; SelectorSaved = true; }
        if (Selector.activeSelf) Selector.SetActive(false);
    }

    public static void RestoreModeSelector()
    {
        if (Selector != null && SelectorSaved) Selector.SetActive(SavedSelectorVisible);
        Selector = null;
        SelectorSaved = false;
    }

    public static void CheckNickname()
    {
        string nick = PhotonNetwork.NickName ?? "";
        if (string.IsNullOrWhiteSpace(nick)) SafetyMods.Toast("Nickname is empty.");
        else if (nick.Length > 12) SafetyMods.Toast($"Nickname is {nick.Length} characters (over 12).");
        else if (!ValidName(nick)) SafetyMods.Toast("Use only A-Z and 0-9 in your nickname. This is not a ban-list check.");
        else SafetyMods.Toast($"Nickname length OK: {nick.Length}/12. Not a ban-list validation.");
    }

    public static void ChangeNickname(bool fromFile)
    {
        if (PhotonNetwork.InRoom) { SafetyMods.Toast("Leave the room before changing nickname."); return; }
        string nickname = fromFile ? PickCustomName() : $"monke{UnityEngine.Random.Range(1000, 10000)}";
        if (string.IsNullOrWhiteSpace(nickname)) { SafetyMods.Toast("No valid custom nicknames available."); return; }
        if (!ValidName(nickname)) { SafetyMods.Toast("Nickname must contain 1-12 letters or digits."); return; }
        PhotonNetwork.NickName = nickname;
        SafetyMods.Toast($"Nickname changed to {nickname}.");
    }

    private static string PickCustomName()
    {
        string path = Path.Combine(Paths.GameRootPath, "ChudOS", "identities.txt");
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            if (!File.Exists(path)) File.WriteAllText(path, "monke\nbanana\nchud\n");
            string[] names = File.ReadAllLines(path).Select(s => s.Trim()).Where(ValidName).ToArray();
            return names.Length == 0 ? "" : names[UnityEngine.Random.Range(0, names.Length)];
        }
        catch (Exception ex) { Debug.LogWarning($"[ChudOS] Could not read identities.txt: {ex.Message}"); return ""; }
    }

    public static void BeginWatchRoomLeave() => WasInRoom = PhotonNetwork.InRoom;

    private static bool ValidName(string name) => name.Length > 0 && name.Length <= 12 && name.All(c => c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9');

    public static void WatchRoomLeave()
    {
        bool isInRoom = PhotonNetwork.InRoom;
        if (WasInRoom && !isInRoom) ChangeNickname(false);
        WasInRoom = isInRoom;
    }

    public static void NicknameLengthAlert()
    {
        if (Time.unscaledTime - LastNicknameAlert < 3f) return;
        LastNicknameAlert = Time.unscaledTime;
        string nickname = PhotonNetwork.NickName ?? "";
        if (nickname.Length > 12 && nickname != LastWarnedName)
        {
            LastWarnedName = nickname;
            SafetyMods.Toast("Nickname is longer than 12 characters.");
        }
        else if (nickname.Length <= 12) LastWarnedName = "";
    }

    public static void ResetGCTime() => NextGC = Time.unscaledTime + 60f;

    public static void AutoGC()
    {
        if (Time.unscaledTime < NextGC) return;
        NextGC = Time.unscaledTime + 60f;
        GC.Collect();
    }

    public static void SetReportRange(int index)
    {
        float[] distances = { 0.35f, 0.7f, 1.5f };
        ReportDistance = distances[Mathf.Clamp(index, 0, distances.Length - 1)];
        foreach (GameObject zone in ReportZones.Values)
            if (zone != null) zone.transform.localScale = Vector3.one * (ReportDistance * 2f);
    }

    private static void RefreshReportLines()
    {
        object? room = PhotonNetwork.CurrentRoom;
        if (!ReferenceEquals(ReportRoom, room))
        {
            ReportRoom = room;
            NextReportLookup = 0f;
            ReportLines.Clear();
            ClearReportZone();
            AntiReportContact = false;
            HasSafeReportPosition = false;
        }
        if (Time.unscaledTime < NextReportLookup) return;
        NextReportLookup = Time.unscaledTime + 1f;
        ReportLines.Clear();
        if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom) return;
        // Runtime scoreboard components cover additive maps without fixed scene paths.
        foreach (var line in UnityEngine.Object.FindObjectsByType<GorillaPlayerScoreboardLine>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (line != null && line.reportButton != null) ReportLines.Add(line);
    }

    private static bool IsMyReportLine(GorillaPlayerScoreboardLine line)
    {
        var player = NetworkSystem.Instance?.LocalPlayer;
        return player != null && line != null && line.linePlayer != null && line.linePlayer.UserId == player.UserId && line.reportButton != null && line.gameObject.activeInHierarchy;
    }

    public static void ReportAlert()
    {
        if (Time.unscaledTime < NextAlertScan) return;
        NextAlertScan = Time.unscaledTime + 0.25f;
        if (Time.unscaledTime - LastReportNotify < 4f) return;
        VRRig? rig = FindNearbyReportRig();
        if (rig == null) return;
        LastReportNotify = Time.unscaledTime;
        SafetyMods.Toast(GetReportPlayerName(rig) + " is near your report button (proximity only; not a confirmed report).");
    }

    public static void DrawReportZone()
    {
        if (Time.unscaledTime < NextZoneScan) return;
        NextZoneScan = Time.unscaledTime + 0.25f;
        RefreshReportLines();
        VisibleReportButtons.Clear();
        foreach (var line in ReportLines)
        {
            if (!IsMyReportLine(line)) continue;
            Transform target = line.reportButton.transform;
            VisibleReportButtons.Add(target);
            if (!ReportZones.TryGetValue(target, out GameObject zone) || zone == null)
            {
                zone = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                zone.name = "ChudOS.LocalReportZone";
                zone.layer = 2;
                Collider collider = zone.GetComponent<Collider>();
                collider.enabled = false;
                UnityEngine.Object.Destroy(collider);
                Shader shader = Shader.Find("Sprites/Default") ?? Shader.Find("Unlit/Color");
                if (shader == null) { UnityEngine.Object.Destroy(zone); continue; }
                zone.GetComponent<Renderer>().material = new Material(shader) { color = new Color(1f, 0.15f, 0.25f, 0.16f) };
                ReportZones[target] = zone;
            }
            zone.transform.position = target.position;
            zone.transform.localScale = Vector3.one * (ReportDistance * 2f);
        }
        StaleReportButtons.Clear();
        foreach (var pair in ReportZones)
            if (!VisibleReportButtons.Contains(pair.Key)) StaleReportButtons.Add(pair.Key);
        foreach (var target in StaleReportButtons)
        {
            DestroyReportZone(ReportZones[target]);
            ReportZones.Remove(target);
        }
    }

    private static void DestroyReportZone(GameObject zone)
    {
        if (zone == null) return;
        Material material = zone.GetComponent<Renderer>().sharedMaterial;
        if (material != null) UnityEngine.Object.Destroy(material);
        UnityEngine.Object.Destroy(zone);
    }

    public static void ClearReportZone()
    {
        foreach (var zone in ReportZones.Values) DestroyReportZone(zone);
        ReportZones.Clear();
    }

    private static float NextAntiReportScan, NextAntiReportAction;
    private static bool AntiReportContact, HasSafeReportPosition;
    private static Vector3 SafeReportPosition;
    private static int AntiReportMethod;

    public static void SetAntiReportMethod(int index)
    {
        AntiReportMethod = Mathf.Clamp(index, 0, 2);
        ResetAntiReport();
    }

    public static void ResetAntiReport()
    {
        NextAntiReportScan = NextAntiReportAction = 0f;
        AntiReportContact = HasSafeReportPosition = false;
    }

    public static void AntiReportDisconnect() => RunAntiReport(1);
    public static void CustomAntiReport() => RunAntiReport(AntiReportMethod);

    private static void RunAntiReport(int method)
    {
        if (Time.unscaledTime < NextAntiReportScan) return;
        NextAntiReportScan = Time.unscaledTime + 0.1f;
        RefreshReportLines();
        if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom)
        {
            AntiReportContact = HasSafeReportPosition = false;
            return;
        }
        if (method == 2 && PortTools.Ready)
        {
            Vector3 body = GorillaLocomotion.GTPlayer.Instance.bodyCollider.transform.position;
            bool away = false;
            foreach (var line in ReportLines)
            {
                if (!IsMyReportLine(line)) continue;
                if ((line.reportButton.transform.position - body).sqrMagnitude < 16f) { away = false; break; }
                away = true;
            }
            if (away) { SafeReportPosition = body; HasSafeReportPosition = true; }
        }
        VRRig? detected = FindNearbyReportRig();
        if (detected == null) { AntiReportContact = false; return; }
        if (AntiReportContact || Time.unscaledTime < NextAntiReportAction) return;
        AntiReportContact = true;
        NextAntiReportAction = Time.unscaledTime + 3f;
        string action = "";
        if (method == 1)
        {
            action = " Disconnecting.";
            NetworkSystem.Instance.ReturnToSinglePlayer();
        }
        else if (method == 2)
        {
            if (HasSafeReportPosition && PortTools.Ready)
            {
                PortTools.Teleport(SafeReportPosition);
                action = " Returned to your last position away from the boards; still connected.";
            }
            else action = " No saved position away from the boards yet.";
        }
        SafetyMods.Toast($"[ANTI-REPORT] {GetReportPlayerName(detected)} is near your report button (not a confirmed report)." + action);
    }

    private static VRRig? FindNearbyReportRig()
    {
        RefreshReportLines();
        if (NetworkSystem.Instance == null || !NetworkSystem.Instance.InRoom || VRRigCache.ActiveRigs == null) return null;
        float range = ReportDistance * ReportDistance;
        foreach (var line in ReportLines)
        {
            if (!IsMyReportLine(line)) continue;
            Vector3 point = line.reportButton.transform.position;
            foreach (VRRig rig in VRRigCache.ActiveRigs)
            {
                if (rig == null || rig == VRRig.LocalRig || rig.isLocal || rig.isOfflineVRRig || rig.leftHandTransform == null || rig.rightHandTransform == null) continue;
                if ((rig.leftHandTransform.position - point).sqrMagnitude <= range || (rig.rightHandTransform.position - point).sqrMagnitude <= range || (rig.leftHand.syncPos - point).sqrMagnitude <= range || (rig.rightHand.syncPos - point).sqrMagnitude <= range) return rig;
            }
        }
        return null;
    }

    private static string GetReportPlayerName(VRRig rig)
    {
        string name = rig.Creator?.NickName ?? "Another player";
        return name.Replace("<", "").Replace(">", "").Replace("\r", " ").Replace("\n", " ");
    }

}
