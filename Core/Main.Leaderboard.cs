// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 Astra

using ChudOS.Core.Managers;
using ChudOS.Libraries;
using ChudOS.Libraries.Notifications;
using ChudOS.Mods.Visuals;
using ChudOS.Stuff;
using UnityEngine;
using ReportKind = GorillaPlayerLineButton.ButtonType;

namespace ChudOS.Core;

public sealed partial class Main
{
    private const int LeaderboardPageSize = 3;
    private static readonly List<NetPlayer> LeaderboardPlayers = new();
    private static readonly List<NetPlayer> CurrentPlayers = new();
    private static NetPlayer? selectedPlayer;
    private static ReportKind? pendingReport;
    private static int leaderboardPage;
    private static float nextReportTime, nextLeaderboardRefresh;
    private static TextMesh? leaderboardFps;
    private static VRRig? reportGunTarget;
    internal static bool LeaderboardOpen { get; private set; }

    [MenuButton("Leaderboard", ButtonType.Press, Category = "Main", Order = 2, Notify = false)]
    public static void OpenLeaderboard()
    {
        ResetLeaderboard();
        SearchManager.Close();
        SoundboardControlOpen = false;
        LeaderboardOpen = true;
        RequestRefresh();
    }

    internal static void CloseLeaderboard()
    {
        ResetLeaderboard();
        CategoryManager.Open(CategoryManager.Main);
    }

    private static void ResetLeaderboard()
    {
        LeaderboardOpen = false;
        selectedPlayer = null;
        pendingReport = null;
        leaderboardPage = 0;
        nextLeaderboardRefresh = 0f;
        leaderboardFps = null;
        LeaderboardPlayers.Clear();
        CurrentPlayers.Clear();
    }

    internal static void PageLeaderboard(int direction)
    {
        if (selectedPlayer != null) return;
        ReadLeaderboard();
        int pages = LeaderboardPages;
        leaderboardPage = (Mathf.Clamp(leaderboardPage, 0, pages - 1) + direction + pages) % pages;
        RequestRefresh();
    }

    private static int LeaderboardPages => Math.Max(1, (LeaderboardPlayers.Count + LeaderboardPageSize - 1) / LeaderboardPageSize);

    private static void ReadLeaderboard()
    {
        LeaderboardPlayers.Clear();
        ReadPlayers(LeaderboardPlayers);
    }

    private static void ReadPlayers(List<NetPlayer> players)
    {
        players.Clear();
        var network = NetworkSystem.Instance;
        if (network == null || !network.InRoom) return;
        if (network.LocalPlayer != null) players.Add(network.LocalPlayer);
        foreach (var peer in network.PlayerListOthers)
            if (peer != null) players.Add(peer);
    }

    private static void UpdateLeaderboard()
    {
        if (!LeaderboardOpen || Time.unscaledTime < nextLeaderboardRefresh) return;
        nextLeaderboardRefresh = Time.unscaledTime + 0.5f;
        ReadPlayers(CurrentPlayers);
        if (!LeaderboardPlayers.SequenceEqual(CurrentPlayers))
        {
            RequestRefresh();
            return;
        }
        if (selectedPlayer is { } selected && leaderboardFps != null)
            SetSongText(leaderboardFps, PlayerFpsLabel(selected));
    }

    private static string LeaderboardName(NetPlayer player)
    {
        string name = player.NickName ?? "Player";
        return name.Replace('<', '＜').Replace('>', '＞').Replace('\n', ' ').Replace('\r', ' ');
    }

    private static void BuildLeaderboard()
    {
        leaderboardFps = null;
        ReadLeaderboard();
        leaderboardPage = Mathf.Clamp(leaderboardPage, 0, LeaderboardPages - 1);
        PageObjects.Add(Text($"Leaderboard · {LeaderboardPlayers.Count} players", 0.31f, 0f, 0.015f).gameObject);
        if (selectedPlayer != null && !LeaderboardPlayers.Any(player => ReferenceEquals(player, selectedPlayer)))
        {
            selectedPlayer = null;
            pendingReport = null;
        }

        if (selectedPlayer is { } selected)
        {
            string name = LeaderboardName(selected);
            var title = Text(name, 0.15f, 0f, 0.018f);
            FitButtonText(title, name, 0.82f);
            PageObjects.Add(title.gameObject);
            leaderboardFps = Text(PlayerFpsLabel(selected), 0.035f, 0f, 0.012f);
            PageObjects.Add(leaderboardFps.gameObject);
            if (CanReport(selected))
            {
                if (pendingReport is { } reason)
                {
                    string label = reason == ReportKind.HateSpeech ? "Hate Speech" : reason.ToString();
                    ControlButton("Confirm " + label + " Report", -0.21f, 0f, 0.9f, SubmitReport);
                    ControlButton("Cancel Report", -0.42f, 0f, 0.9f, () => { pendingReport = null; RequestRefresh(); });
                }
                else
                {
                    ControlButton("Report Cheating", -0.16f, 0f, 0.9f, () => SelectReport(ReportKind.Cheating));
                    ControlButton("Report Toxicity", -0.33f, 0f, 0.9f, () => SelectReport(ReportKind.Toxicity));
                    ControlButton("Report Hate Speech", -0.50f, 0f, 0.9f, () => SelectReport(ReportKind.HateSpeech));
                }
            }
            ControlButton("Back to Players", -0.67f, 0f, 0.9f, () => { selectedPlayer = null; pendingReport = null; RequestRefresh(); });
            return;
        }

        PageObjects.Add(Text($"Page {leaderboardPage + 1}/{LeaderboardPages}", 0.17f, 0f, 0.012f).gameObject);
        if (LeaderboardPlayers.Count == 0)
            PageObjects.Add(Text("Join a room to list players.", -0.13f, 0f, 0.014f).gameObject);
        for (int row = 0; row < LeaderboardPageSize; row++)
        {
            int index = leaderboardPage * LeaderboardPageSize + row;
            if (index >= LeaderboardPlayers.Count) break;
            var player = LeaderboardPlayers[index];
            ControlButton(LeaderboardName(player), -0.02f - row * 0.19f, 0f, 0.9f,
                () => { selectedPlayer = player; pendingReport = null; RequestRefresh(); });
        }
        ControlButton("Back to Main", -0.67f, 0f, 0.9f, CloseLeaderboard);
    }

    private static string PlayerFpsLabel(NetPlayer player)
    {
        int fps = NetworkSystem.Instance?.LocalPlayer == player ? LastFps : ReadRemoteFps(player);
        return fps > 0 ? $"FPS: {fps}" : "FPS: Unavailable";
    }

    private static int ReadRemoteFps(NetPlayer player)
    {
        if (VRRigCache.ActiveRigs == null) return -1;
        foreach (VRRig rig in VRRigCache.ActiveRigs)
            if (rig != null && rig.Creator == player) return AstraNameTagRuntime.ReadFps(rig);
        return -1;
    }

    private static bool CanReport(NetPlayer player)
    {
        var network = NetworkSystem.Instance;
        return network != null && network.InRoom && network.LocalPlayer != null &&
            network.LocalPlayer != player && !string.IsNullOrWhiteSpace(player.UserId) &&
            network.PlayerListOthers.Any(peer => ReferenceEquals(peer, player));
    }

    private static void SelectReport(ReportKind reason)
    {
        pendingReport = reason;
        RequestRefresh();
    }

    private static void SubmitReport()
    {
        if (selectedPlayer is not { } player || pendingReport is not { } reason) return;
        pendingReport = null;
        RequestRefresh();
        if (!CanReport(player))
        {
            NotifyLib.SendNotificationALL("That player is no longer available to report.", 3500);
            return;
        }
        if (Time.unscaledTime < nextReportTime)
        {
            NotifyLib.SendNotificationALL("Please wait before submitting another report.", 3500);
            return;
        }
        nextReportTime = Time.unscaledTime + 5f;
        try
        {
            GorillaPlayerScoreboardLine.ReportPlayer(player.UserId, reason, player.NickName ?? "Player");
            NotifyLib.SendNotificationALL("Report submitted for " + LeaderboardName(player) + ".", 3500);
        }
        catch (Exception ex)
        {
            Debug.LogWarning($"[{Constantss.GUID}] Player report failed: {ex.GetType().Name}");
            NotifyLib.SendNotificationALL("The game could not submit the report.", 3500);
        }
    }

    [MenuButton("Report Gun", ButtonType.Toggle, Category = "Player", Order = 108, Description = "Aim at a player and select them to open the report confirmation page")]
    public static void ReportGun()
    {
        if (!PortTools.Ready) { GunLib.Hide(); return; }
        if (!GunLib.UpdateRigGun(GunLib.AimHand, GunLib.AimPressed, GunLib.SelectPressed, ref reportGunTarget)) return;
        if (reportGunTarget?.Creator is not { } player || !CanReport(player)) return;
        ButtonManager.SetEnabled("Report Gun", false);
        if (!IsMenuOpen) SwitchMenu(false);
        OpenLeaderboard();
        selectedPlayer = player;
    }

    [MenuEnable("Report Gun")]
    public static void StartReportGun() => PortTools.ClaimPointer("Report Gun");

    [MenuDisable("Report Gun")]
    public static void StopReportGun() { reportGunTarget = null; GunLib.Cleanup(); }
}
