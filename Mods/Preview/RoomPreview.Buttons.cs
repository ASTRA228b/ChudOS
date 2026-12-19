// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class RoomPreview
{
    [MenuButton("Team Draft Board", ButtonType.Toggle, Category = "Room", Order = 4068, runOption = RunOption.Once, Description = "Preview. Run a voluntary captain draft and publish bounded team assignments to opted-in peers.")]
    public static void Start68() => Enable<RoomPreview>("Team Draft Board");
    [MenuDisable("Team Draft Board")]
    public static void Stop68() => Disable("Team Draft Board");
    [MenuButton("Room Tournament Bracket", ButtonType.Toggle, Category = "Room", Order = 4069, runOption = RunOption.Once, Description = "Preview. Maintain local or opt-in match pairings, results and next-round advancement.")]
    public static void Start69() => Enable<RoomPreview>("Room Tournament Bracket");
    [MenuDisable("Room Tournament Bracket")]
    public static void Stop69() => Disable("Room Tournament Bracket");
    [MenuButton("Lobby Turn Queue", ButtonType.Toggle, Category = "Room", Order = 4070, runOption = RunOption.Once, Description = "Preview. Let opted-in users join, leave and advance a voluntary activity queue.")]
    public static void Start70() => Enable<RoomPreview>("Lobby Turn Queue");
    [MenuDisable("Lobby Turn Queue")]
    public static void Stop70() => Disable("Lobby Turn Queue");
    [MenuButton("Room Vote Board", ButtonType.Toggle, Category = "Room", Order = 4071, runOption = RunOption.Once, Description = "Preview. Create bounded expiring polls and count one current vote per participating peer.")]
    public static void Start71() => Enable<RoomPreview>("Room Vote Board");
    [MenuDisable("Room Vote Board")]
    public static void Stop71() => Disable("Room Vote Board");
    [MenuButton("Synchronized Start Clock", ButtonType.Toggle, Category = "Room", Order = 4072, runOption = RunOption.Once, Description = "Preview. Schedule an acknowledged future start timestamp for compatible consenting peers.")]
    public static void Start72() => Enable<RoomPreview>("Synchronized Start Clock");
    [MenuDisable("Synchronized Start Clock")]
    public static void Stop72() => Disable("Synchronized Start Clock");
    [MenuButton("Co-op Route Relay", ButtonType.Toggle, Category = "Room", Order = 4073, runOption = RunOption.Once, Description = "Preview. Assign voluntary relay legs and time handoffs through checkpoints.")]
    public static void Start73() => Enable<RoomPreview>("Co-op Route Relay");
    [MenuDisable("Co-op Route Relay")]
    public static void Stop73() => Disable("Co-op Route Relay");
    [MenuButton("Shared Challenge Board", ButtonType.Toggle, Category = "Room", Order = 4074, runOption = RunOption.Once, Description = "Preview. Publish bounded challenge definitions and track voluntary completion events.")]
    public static void Start74() => Enable<RoomPreview>("Shared Challenge Board");
    [MenuDisable("Shared Challenge Board")]
    public static void Stop74() => Disable("Shared Challenge Board");
    [MenuButton("Room Playlist", ButtonType.Toggle, Category = "Room", Order = 4075, runOption = RunOption.Once, Description = "Preview. Prepare a sequence of rooms and ask the local user before each normal join.")]
    public static void Start75() => Enable<RoomPreview>("Room Playlist");
    [MenuDisable("Room Playlist")]
    public static void Stop75() => Disable("Room Playlist");
    [MenuButton("Opt-In Room Bulletin", ButtonType.Toggle, Category = "Room", Order = 4076, runOption = RunOption.Once, Description = "Preview. Publish bounded expiring posts to compatible subscribers with mute and removal.")]
    public static void Start76() => Enable<RoomPreview>("Opt-In Room Bulletin");
    [MenuDisable("Opt-In Room Bulletin")]
    public static void Stop76() => Disable("Opt-In Room Bulletin");
    [MenuButton("Party Rejoin Coordinator", ButtonType.Toggle, Category = "Room", Order = 4077, runOption = RunOption.Once, Description = "Preview. Exchange meeting acknowledgements and explicitly approved normal rejoin plans.")]
    public static void Start77() => Enable<RoomPreview>("Party Rejoin Coordinator");
    [MenuDisable("Party Rejoin Coordinator")]
    public static void Stop77() => Disable("Party Rejoin Coordinator");
}
