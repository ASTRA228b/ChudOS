// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using Newtonsoft.Json;
using Photon.Pun;
using UnityEngine;
using Board = ChudOS.Mods.Preview.RoomBoardState;

namespace ChudOS.Mods.Preview;
internal sealed partial class RoomPreview : PreviewFeature
{
    private static Board NewBoard() => new()
    {
        Session = Guid.NewGuid().ToString("N")
    };
    private Board state = NewBoard();
    private string input = "", key = "";
    private int host, revision = -1;
    private float next;
    private bool publish, dirty;
    private readonly Dictionary<int, string> requests = new();
    protected override void Setup()
    {
        Open();
        key = "chudos.board.v1." + Mode.Replace(" ", "");
        Status = "Local board. Share explicitly or select a consenting host.";
    }

    protected override void Tick()
    {
        if (Mode == "Co-op Route Relay" && Editing && state.Points.Count < 32 && PickSurface(out var point, out _))
        {
            state.Points.Add(Values(point));
            dirty = true;
        }

        if (!PhotonNetwork.InRoom || Time.unscaledTime < next)
            return;
        next = Time.unscaledTime + 2;
        if (host > 0 && host != PhotonNetwork.LocalPlayer.ActorNumber)
        {
            var player = PhotonNetwork.CurrentRoom.GetPlayer(host);
            if (player == null || !player.CustomProperties.TryGetValue(key, out var raw) || raw is not string json || json.Length > 4096)
            {
                Status = "Host unavailable";
                return;
            }

            try
            {
                var incoming = JsonConvert.DeserializeObject<Board>(json, new JsonSerializerSettings { MaxDepth = 8, TypeNameHandling = TypeNameHandling.None });
                if (!Valid(incoming) || incoming!.Session == state.Session && incoming.Revision < revision)
                    return;
                state = incoming;
                revision = state.Revision;
                Status = "Following host " + host + " | Revision " + revision;
            }
            catch (JsonException)
            {
                Status = "Invalid board rejected";
            }
        }
        else if (publish && (dirty || PhotonNetwork.Time > state.Expires - 300))
        {
            state.Revision++;
            state.Expires = PhotonNetwork.Time + 600;
            string json = JsonConvert.SerializeObject(state);
            if (System.Text.Encoding.UTF8.GetByteCount(json) <= 4096 && Valid(state))
            {
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key, json } });
                dirty = false;
                Status = "Shared board revision " + state.Revision;
            }
            else
                Status = "Board exceeds the bounded sharing schema or payload limit";
        }

        if (publish && Mode == "Room Vote Board")
        {
            foreach (int actor in state.Choices.Keys.Where(a => !PhotonNetwork.CurrentRoom.Players.ContainsKey(a)).ToArray())
            {
                state.Choices.Remove(actor);
                dirty = true;
            }

            foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                if (player.CustomProperties.TryGetValue(key + ".vote", out var raw) && raw is string vote && vote.StartsWith(state.Session + "|", StringComparison.Ordinal) && int.TryParse(vote.Substring(33), out int choice) && choice >= 0 && choice < state.Rows.Count && state.Choices.Count < 64 && (!state.Choices.TryGetValue(player.ActorNumber, out var old) || old != choice))
                {
                    state.Choices[player.ActorNumber] = choice;
                    dirty = true;
                }
        }

        if (publish)
            CollectRequests();
    }

    private static bool Valid(Board? board) => board != null && board.Valid(PhotonNetwork.Time);
    private bool Editing => host == 0 || !PhotonNetwork.InRoom || host == PhotonNetwork.LocalPlayer.ActorNumber;

    protected override void Panel()
    {
        Text(Editing ? "Your board" : "Read-only host board");
        if (Editing)
        {
            input = GUILayout.TextField(input, 96);
            if (Button("Add entry") && state.Rows.Count < 32 && input.Trim().Length > 0)
            {
                state.Rows.Add(Clean(input));
                if (Mode is "Lobby Turn Queue" or "Co-op Route Relay")
                    state.Actors.Add(0);
                input = "";
                dirty = true;
            }

            if (PhotonNetwork.InRoom && Button(publish ? "Stop sharing" : "Share this board"))
            {
                publish = !publish;
                dirty = true;
                host = 0;
                if (!publish)
                    RemovePublication();
            }
        }

        if (PhotonNetwork.InRoom)
        {
            foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                if (!player.IsLocal && player.CustomProperties.TryGetValue(key, out var raw) && raw is string && Button("Follow board: " + player.NickName))
                {
                    publish = false;
                    RemovePublication();
                    host = player.ActorNumber;
                    revision = -1;
                    next = 0;
                }

            if (host > 0 && Button("Return to my local board"))
            {
                host = 0;
                state = NewBoard();
                revision = -1;
            }
        }

        switch (Mode)
        {
            case "Team Draft Board":
                Text("Select each entry to draft alternately to Team A / B");
                for (int i = 0; i < state.Rows.Count; i++)
                {
                    int index = i;
                    string team = state.Choices.TryGetValue(i, out var t) ? t == 1 ? " A" : " B" : " Unpicked";
                    if (Button(state.Rows[i] + team) && Editing && !state.Choices.ContainsKey(index))
                    {
                        state.Choices[index] = state.Turn++ % 2 + 1;
                        dirty = true;
                    }
                }

                break;
            case "Room Tournament Bracket":
                Text("Click a winner in each pair to advance");
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button((i / 2 + 1) + ": " + state.Rows[i]) && Editing)
                    {
                        state.Choices[i / 2] = i;
                        dirty = true;
                    }

                if (Editing && state.Rows.Count > 1 && Button("Advance completed round") && state.Choices.Count == (state.Rows.Count + 1) / 2)
                {
                    state.Rows = state.Choices.OrderBy(p => p.Key).Select(p => state.Rows[p.Value]).ToList();
                    state.Choices.Clear();
                    state.Round++;
                    dirty = true;
                }

                break;
            case "Lobby Turn Queue":
                if (PhotonNetwork.InRoom)
                {
                    if (Button("Join turn queue"))
                        Request("join");
                    if (Button("Leave turn queue"))
                        Request("leave");
                }

                foreach (var row in state.Rows)
                    Text(row);
                if (Editing && state.Rows.Count > 0 && Button("Advance queue"))
                {
                    state.Rows.RemoveAt(0);
                    if (state.Actors.Count > 0)
                        state.Actors.RemoveAt(0);
                    dirty = true;
                }

                break;
            case "Room Vote Board":
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button(state.Rows[i] + " | " + state.Choices.Values.Count(v => v == i) + " votes") && PhotonNetwork.InRoom)
                    {
                        PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key + ".vote", state.Session + "|" + i } });
                    }

                break;
            case "Synchronized Start Clock":
                if (Editing && Button("Schedule start in 10 seconds"))
                {
                    state.Start = PhotonNetwork.InRoom ? PhotonNetwork.Time + 10 : Time.unscaledTimeAsDouble + 10;
                    state.Choices.Clear();
                    dirty = true;
                }

                double now = PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble;
                Text(state.Start <= 0 ? "Not scheduled" : state.Start > now ? "Start in " + (state.Start - now).ToString("F1") : "GO");
                if (PhotonNetwork.InRoom && state.Start > 0 && Button("Acknowledge this start"))
                    PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key + ".ack", state.Session + "|" + state.Start.ToString("R", System.Globalization.CultureInfo.InvariantCulture) } });
                Text("Acknowledged: " + state.Choices.Count);
                break;
            case "Co-op Route Relay":
                Text("Leg " + (state.Turn + 1) + " | Gates " + state.Points.Count + " | Elapsed " + (state.Start > 0 ? Math.Max(0, (PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble) - state.Start).ToString("F1") : "0") + "s");
                if (Editing && PhotonNetwork.InRoom)
                    foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
                        if (state.Rows.Count < 32 && Button("Assign leg: " + peer.NickName))
                        {
                            state.Rows.Add(Clean(peer.NickName));
                            state.Actors.Add(peer.ActorNumber);
                            dirty = true;
                        }

                Text("Host: gun places ordered checkpoint gates. Each runner confirms at their checkpoint.");
                if (Editing && state.Rows.Count > 0 && state.Points.Count >= state.Rows.Count && Button("Start relay"))
                {
                    state.Turn = 0;
                    state.Start = PhotonNetwork.InRoom ? PhotonNetwork.Time : Time.unscaledTimeAsDouble;
                    dirty = true;
                }

                foreach (var row in state.Rows)
                    Text(row);
                if (Button("Confirm checkpoint handoff") && state.Turn < state.Rows.Count)
                {
                    if (PhotonNetwork.InRoom)
                        Request("leg:" + state.Turn);
                    else if (AtGate(0, state.Turn))
                    {
                        state.Turn++;
                        dirty = true;
                    }
                }

                break;
            case "Shared Challenge Board":
                for (int i = 0; i < state.Rows.Count; i++)
                    if (Button((state.Choices.ContainsKey(i) ? "Done: " : "Todo: ") + state.Rows[i]))
                    {
                        if (!Editing)
                        {
                            Request("done:" + i);
                            continue;
                        }

                        if (state.Choices.ContainsKey(i))
                            state.Choices.Remove(i);
                        else
                            state.Choices[i] = 1;
                        dirty = true;
                    }

                break;
            case "Room Playlist":
                foreach (var code in state.Rows.ToArray())
                    if (Button("Join normally: " + code))
                        ChudOS.Mods.Room.Room.JoinRoom(code);
                Text("Joining always requires your click and normal game authentication.");
                break;
            case "Opt-In Room Bulletin":
                foreach (var row in state.Rows)
                    Text(row);
                if (Editing && state.Rows.Count > 0 && Button("Remove oldest post"))
                {
                    state.Rows.RemoveAt(0);
                    dirty = true;
                }

                break;
            case "Party Rejoin Coordinator":
                Text("Meeting acknowledgements: " + state.Choices.Count);
                if (PhotonNetwork.InRoom && state.Rows.Count > 0 && Button("Acknowledge meeting room"))
                    PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key + ".ack", state.Session + "|" + state.Rows[0] } });
                foreach (var code in state.Rows)
                {
                    Text("Meeting room: " + code);
                    if (Button("Approve normal join: " + code))
                        ChudOS.Mods.Room.Room.JoinRoom(code);
                }

                Text("No authentication or ban changes. You approve each join.");
                break;
        }

        if (Editing && Button("Clear board"))
        {
            state = NewBoard();
            dirty = true;
        }
    }

    private static string Clean(string input) => CompanionProtocol.Text(input, 96).Trim();
    private void Request(string action)
    {
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key + ".request", action + "|" + state.Session + "|" + Guid.NewGuid().ToString("N") } });
    }

    private bool AtGate(int actor, int leg)
    {
        if (state.Start <= 0 || leg < 0 || leg >= state.Points.Count)
            return false;
        if (leg < state.Actors.Count && state.Actors[leg] > 0 && actor != state.Actors[leg])
            return false;
        if (actor == 0 || PhotonNetwork.LocalPlayer.ActorNumber == actor)
            return Vector3.Distance(CreativeTools.Position, V(state.Points[leg])) < .7f;
        foreach (var rig in VRRigCache.ActiveRigs)
            if (rig != null && rig.Creator?.ActorNumber == actor)
                return Vector3.Distance(rig.transform.position, V(state.Points[leg])) < .9f;
        return false;
    }

    private void CollectRequests()
    {
        foreach (int actor in requests.Keys.Where(a => !PhotonNetwork.CurrentRoom.Players.ContainsKey(a)).ToArray())
            requests.Remove(actor);
        foreach (var peer in PhotonNetwork.CurrentRoom.Players.Values)
        {
            if (Mode == "Synchronized Start Clock" && peer.CustomProperties.TryGetValue(key + ".ack", out var ack) && ack is string time && state.Start > 0 && time == state.Session + "|" + state.Start.ToString("R", System.Globalization.CultureInfo.InvariantCulture) && state.Choices.Count < 64 && !state.Choices.ContainsKey(peer.ActorNumber))
            {
                state.Choices[peer.ActorNumber] = 1;
                dirty = true;
            }

            if (Mode == "Party Rejoin Coordinator" && peer.CustomProperties.TryGetValue(key + ".ack", out var meeting) && meeting is string code && state.Rows.Count > 0 && code == state.Session + "|" + state.Rows[0] && state.Choices.Count < 64 && !state.Choices.ContainsKey(peer.ActorNumber))
            {
                state.Choices[peer.ActorNumber] = 1;
                dirty = true;
            }

            if (!peer.CustomProperties.TryGetValue(key + ".request", out var raw) || raw is not string request || request.Length > 80 || requests.TryGetValue(peer.ActorNumber, out var old) && old == request || requests.Count >= 64 && !requests.ContainsKey(peer.ActorNumber))
                continue;
            requests[peer.ActorNumber] = request;
            string[] pieces = request.Split('|');
            if (pieces.Length != 3 || pieces[1] != state.Session || pieces[2].Length != 32 || !pieces[2].All(Uri.IsHexDigit))
                continue;
            string action = pieces[0];
            if (Mode == "Lobby Turn Queue")
            {
                int at = state.Actors.IndexOf(peer.ActorNumber);
                if (action == "join" && at < 0 && state.Rows.Count < 32)
                {
                    state.Rows.Add(Clean(peer.NickName));
                    state.Actors.Add(peer.ActorNumber);
                    dirty = true;
                }

                if (action == "leave" && at >= 0)
                {
                    state.Rows.RemoveAt(at);
                    state.Actors.RemoveAt(at);
                    dirty = true;
                }
            }

            if (Mode == "Shared Challenge Board" && action.StartsWith("done:", StringComparison.Ordinal) && int.TryParse(action.Substring(5), out int challenge) && challenge >= 0 && challenge < state.Rows.Count)
            {
                state.Choices[challenge] = 1;
                dirty = true;
            }

            if (Mode == "Co-op Route Relay" && action.StartsWith("leg:", StringComparison.Ordinal) && int.TryParse(action.Substring(4), out int leg) && leg == state.Turn && leg < state.Rows.Count && AtGate(peer.ActorNumber, leg))
            {
                state.Turn++;
                dirty = true;
            }
        }
    }

    private void RemovePublication()
    {
        if (PhotonNetwork.InRoom)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { key, null }, { key + ".vote", null }, { key + ".request", null }, { key + ".ack", null } });
    }

    protected override void Cleanup()
    {
        RemovePublication();
        base.Cleanup();
    }
}
