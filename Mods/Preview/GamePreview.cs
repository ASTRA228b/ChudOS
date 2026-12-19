// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using UnityEngine;
using Photon.Pun;
using ExitGames.Client.Photon;
using Photon.Realtime;

namespace ChudOS.Mods.Preview;
internal sealed partial class GamePreview : PreviewFeature
{
    private readonly BoardRules board = new();
    private readonly List<Vector2Int> snake = new();
    private readonly bool[] bricks = new bool[40];
    private readonly int[] fleet = new int[64];
    private Vector2 ball, velocity;
    private Vector2Int direction = Vector2Int.right, food;
    private float clock, paddle = .5f;
    private int score, lives = 3, clue;
    private string clues = "Stump entrance\nForest tree\nReturn to stump";
    private bool playing, flagMode;
    private int partner, sendSequence, receiveSequence, pending = -1;
    private string nonce = Guid.NewGuid().ToString("N"), remoteNonce = "";
    private bool ready, remoteReady, myTurn, networkFinished;
    private float nextReady;
    private TextMesh? vrBoard;
    private int vrCursor, vrPeer;
    private float nextMove, nextBoard;
    private bool vrPressed, vrReset;
    private readonly int[] shots = new int[64];
    private readonly bool[] incomingShots = new bool[64];
    private const string BattleKey = "chudos.battleship.v1";
    protected override void Setup()
    {
        Open();
        foreach (var button in ChudOS.Core.Managers.ButtonManager.Buttons.ToArray())
            if (button.Enabled && button.Name != Mode && (button.Run.Method.DeclaringType == typeof(GamePreview) || button.Run.Method.DeclaringType == typeof(TablePreview)))
                ChudOS.Core.Managers.ButtonManager.SetEnabled(button, false);
        Reset();
        if (Mode == "Battleship" && PhotonNetwork.InRoom)
        {
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { BattleKey, nonce } });
            PhotonNetwork.NetworkingClient.EventReceived += ReceiveBattle;
        }
    }

    private void Reset()
    {
        board.Reset(Mode);
        snake.Clear();
        snake.Add(new Vector2Int(4, 4));
        direction = Vector2Int.right;
        food = new Vector2Int(7, 4);
        ball = new Vector2(.5f, .4f);
        velocity = new Vector2(.3f, .35f);
        for (int i = 0; i < bricks.Length; i++)
            bricks[i] = true;
        Array.Clear(fleet, 0, 64);
        score = clue = 0;
        lives = 3;
        playing = false;
        clock = 0;
        Status = "Local game / hot-seat controls";
        partner = 0;
        ready = remoteReady = false;
        nonce = Guid.NewGuid().ToString("N");
        remoteNonce = "";
        sendSequence = receiveSequence = 0;
        pending = -1;
        networkFinished = false;
        Array.Clear(shots, 0, 64);
        Array.Clear(incomingShots, 0, 64);
        if (Mode == "Battleship" && PhotonNetwork.InRoom)
            PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { BattleKey, nonce } });
    }

    protected override void Tick()
    {
        Controller();
        if (Mode == "Battleship" && partner > 0 && (!PhotonNetwork.InRoom || PhotonNetwork.CurrentRoom.GetPlayer(partner)is not { } peer || !peer.CustomProperties.TryGetValue(BattleKey, out var current) || current is not string session || remoteNonce.Length > 0 && session != remoteNonce))
        {
            partner = 0;
            ready = remoteReady = false;
            Status = "Opponent left or reset; fleet stayed local";
        }

        if (Mode == "Battleship" && partner > 0 && ready && !remoteReady && Time.time > nextReady)
        {
            nextReady = Time.time + 2;
            SendBattle(0, -1, false);
        }

        if (!playing)
            return;
        float dt = Mathf.Min(.04f, Time.unscaledDeltaTime);
        clock += dt;
        if (Mode == "Snake Arcade" && clock > .2f)
        {
            clock = 0;
            var next = snake[0] + direction;
            if (next.x < 0 || next.y < 0 || next.x > 11 || next.y > 11 || snake.Contains(next))
            {
                playing = false;
                Status = "Game over: " + score;
                return;
            }

            snake.Insert(0, next);
            if (next == food)
            {
                score++;
                do
                {
                    food = new Vector2Int(UnityEngine.Random.Range(0, 12), UnityEngine.Random.Range(0, 12));
                }
                while (snake.Contains(food));
            }
            else
                snake.RemoveAt(snake.Count - 1);
        }

        if (Mode == "Breakout Arcade")
        {
            ball += velocity * dt;
            if (ball.x < 0 || ball.x > 1)
            {
                velocity.x = -velocity.x;
                ball.x = Mathf.Clamp01(ball.x);
            }

            if (ball.y > 1)
                velocity.y = -Mathf.Abs(velocity.y);
            if (ball.y < .08f && velocity.y < 0 && Mathf.Abs(ball.x - paddle) < .13f)
            {
                velocity.y = Mathf.Abs(velocity.y);
                velocity.x = (ball.x - paddle) * 3;
            }

            if (ball.y < 0)
            {
                lives--;
                ball = new Vector2(.5f, .4f);
                velocity = new Vector2(.3f, .35f);
                if (lives <= 0)
                    playing = false;
            }

            if (ball.y > .65f && ball.y < .95f)
            {
                int x = Mathf.Clamp((int)(ball.x * 8), 0, 7), y = Mathf.Clamp((int)((ball.y - .65f) / .06f), 0, 4), i = y * 8 + x;
                if (bricks[i])
                {
                    bricks[i] = false;
                    score++;
                    velocity.y = -velocity.y;
                }
            }

            if (score == 40)
            {
                playing = false;
                Status = "All bricks cleared";
            }
        }
    }

    protected override void Panel()
    {
        if (Button("Reset"))
            Reset();
        if (Mode is "Connect Four" or "Reversi" or "Minesweeper" or "Sliding Tile Puzzle" or "Checkers" or "Chess Tactics" or "Disc Stack Puzzle")
        {
            Text(board.Message + " | Moves " + board.Moves);
            if (Mode == "Minesweeper" && Button(flagMode ? "Flag mode ON" : "Flag mode OFF"))
                flagMode = !flagMode;
            if (Mode == "Disc Stack Puzzle")
            {
                for (int peg = 0; peg < 3; peg++)
                {
                    string s = "Peg " + (peg + 1) + ": ";
                    for (int j = 0; j < 8; j++)
                        if (board.Cells[peg * 8 + j] > 0)
                            s += board.Cells[peg * 8 + j] + " ";
                    if (Button(s))
                        board.Choose(peg);
                }

                return;
            }

            int w = Mode == "Sliding Tile Puzzle" ? 4 : Mode == "Connect Four" ? 7 : 8, h = Mode == "Sliding Tile Puzzle" ? 4 : Mode == "Connect Four" ? 6 : 8;
            for (int y = 0; y < h; y++)
            {
                GUILayout.BeginHorizontal();
                for (int x = 0; x < w; x++)
                {
                    int i = y * w + x, n = board.Cells[i];
                    string label = Mode == "Minesweeper" ? board.Flags[i] ? "F" : !board.Revealed[i] ? "?" : n < 0 ? "*" : n.ToString() : n == 0 ? "." : n.ToString();
                    if (ChudOS.Core.AGUI.GUIHelpers.MenuHelper.Button(label, GUILayout.Width(35), GUILayout.Height(26)))
                        board.Choose(i, flagMode);
                }

                GUILayout.EndHorizontal();
            }

            return;
        }

        if (Mode == "Snake Arcade")
        {
            Text("Score " + score);
            if (Button(playing ? "Pause" : "Start"))
                playing = !playing;
            if (Button("Up") && direction != Vector2Int.down)
                direction = Vector2Int.up;
            GUILayout.BeginHorizontal();
            if (Button("Left") && direction != Vector2Int.right)
                direction = Vector2Int.left;
            if (Button("Right") && direction != Vector2Int.left)
                direction = Vector2Int.right;
            GUILayout.EndHorizontal();
            if (Button("Down") && direction != Vector2Int.up)
                direction = Vector2Int.down;
            var rect = GUILayoutUtility.GetRect(300, 220);
            GUI.Box(rect, "");
            foreach (var p in snake)
                GUI.Box(new Rect(rect.x + p.x * 18, rect.y + (11 - p.y) * 18, 17, 17), "");
            GUI.Label(new Rect(rect.x + food.x * 18, rect.y + (11 - food.y) * 18, 18, 18), "+");
            return;
        }

        if (Mode == "Breakout Arcade")
        {
            Text("Score " + score + " | Lives " + lives);
            paddle = Slider("Paddle", paddle, .1f, .9f);
            if (Button(playing ? "Pause" : "Start"))
                playing = !playing;
            var rect = GUILayoutUtility.GetRect(300, 220);
            GUI.Box(rect, "");
            GUI.Box(new Rect(rect.x + paddle * 300 - 35, rect.y + 200, 70, 8), "");
            GUI.Label(new Rect(rect.x + ball.x * 300, rect.y + (1 - ball.y) * 210, 15, 15), "o");
            for (int i = 0; i < 40; i++)
                if (bricks[i])
                    GUI.Box(new Rect(rect.x + i % 8 * 37, rect.y + 10 + i / 8 * 12, 34, 10), "");
            return;
        }

        if (Mode == "Battleship")
        {
            if (PhotonNetwork.InRoom)
            {
                foreach (var player in PhotonNetwork.CurrentRoom.Players.Values)
                    if (!player.IsLocal && player.CustomProperties.TryGetValue(BattleKey, out var active) && active is string && Button("Play with " + player.NickName))
                    {
                        Reset();
                        partner = player.ActorNumber;
                    }
            }

            if (partner > 0)
            {
                BattlePanel();
                return;
            }

            Text("Local hot-seat: place five ship cells, then opponent fires. Pass the controls without revealing the board.");
            if (Button(playing ? "Restart setup" : "Hide fleet and start"))
            {
                if (playing)
                    Reset();
                else if (fleet.Count(n => n == 1) == 5)
                    playing = true;
            }

            for (int y = 0; y < 8; y++)
            {
                GUILayout.BeginHorizontal();
                for (int x = 0; x < 8; x++)
                {
                    int i = y * 8 + x;
                    if (ChudOS.Core.AGUI.GUIHelpers.MenuHelper.Button(playing ? (fleet[i] >= 2 ? fleet[i] == 3 ? "X" : "o" : "?") : fleet[i] == 1 ? "S" : ".", GUILayout.Width(32)))
                    {
                        if (!playing)
                        {
                            if (fleet[i] == 1)
                                fleet[i] = 0;
                            else if (fleet.Count(n => n == 1) < 5)
                                fleet[i] = 1;
                        }
                        else if (fleet[i] < 2)
                        {
                            fleet[i] = fleet[i] == 1 ? 3 : 2;
                            score++;
                            if (fleet.Count(n => n == 3) == 5)
                            {
                                Status = "Fleet sunk in " + score + " shots";
                                playing = false;
                            }
                        }
                    }
                }

                GUILayout.EndHorizontal();
            }

            return;
        }

        if (Mode == "Treasure Hunt")
        {
            clues = GUILayout.TextArea(clues, 1024);
            var steps = clues.Split('\n').Take(16).ToArray();
            Text(clue < steps.Length ? "Clue " + (clue + 1) + ": " + steps[clue] : "Hunt complete");
            if (clue < steps.Length && Button("Confirm reached clue"))
                clue++;
            return;
        }

        Text("This game's world simulation is opened separately.");
    }

    private void BattlePanel()
    {
        Text("Fleet cells are never published. Select five cells, then both players ready.");
        if (!ready && fleet.Count(n => n == 1) == 5 && Button("Ready my fleet"))
        {
            ready = true;
            myTurn = PhotonNetwork.LocalPlayer.ActorNumber < partner;
            SendBattle(0, -1, false);
        }

        Text(!ready ? "Place fleet" : !remoteReady ? "Waiting for opponent" : networkFinished ? Status : myTurn ? pending >= 0 ? "Waiting for shot result" : "Your shot" : "Opponent's turn");
        for (int y = 0; y < 8; y++)
        {
            GUILayout.BeginHorizontal();
            for (int x = 0; x < 8; x++)
            {
                int i = y * 8 + x;
                string text = !ready ? (fleet[i] == 1 ? "S" : ".") : shots[i] == 3 ? "X" : shots[i] == 2 ? "o" : "?";
                if (ChudOS.Core.AGUI.GUIHelpers.MenuHelper.Button(text, GUILayout.Width(32)))
                {
                    if (!ready)
                    {
                        if (fleet[i] == 1)
                            fleet[i] = 0;
                        else if (fleet.Count(n => n == 1) < 5)
                            fleet[i] = 1;
                    }
                    else if (remoteReady && myTurn && !networkFinished && pending < 0 && shots[i] == 0)
                    {
                        pending = i;
                        SendBattle(1, i, false);
                    }
                }
            }

            GUILayout.EndHorizontal();
        }

        Text("Own cells hit: " + incomingShots.Select((hit, i) => hit && fleet[i] == 1).Count(v => v) + " / 5 | Opponent hits: " + score);
    }

    private void Controller()
    {
        if (!UnityEngine.XR.XRSettings.isDeviceActive)
            return;
        if (vrBoard == null)
            vrBoard = Label("", CreativeTools.Head.position + Forward * .8f, .013f);
        vrBoard.transform.rotation = CreativeTools.Head.rotation;
        bool select = CreativeTools.Pressed(InputLib.RightTrigger, ref vrPressed);
        bool reset = CreativeTools.Pressed(LG && RG, ref vrReset);
        if (ChudOS.Core.Main.IsMenuOpen)
        {
            vrBoard.text = "Close ChudOS to use " + Mode;
            return;
        }

        if (reset)
            Reset();
        Vector2 axis = InputLib.LeftJoyStickAxis;
        if (Mode == "Snake Arcade")
        {
            if (axis.sqrMagnitude > .4f)
            {
                var desired = Mathf.Abs(axis.x) > Mathf.Abs(axis.y) ? new Vector2Int(axis.x > 0 ? 1 : -1, 0) : new Vector2Int(0, axis.y > 0 ? 1 : -1);
                if (desired != -direction)
                    direction = desired;
            }

            if (select)
                playing = !playing;
        }
        else if (Mode == "Breakout Arcade")
        {
            paddle = Mathf.Clamp(paddle + axis.x * Time.unscaledDeltaTime, .1f, .9f);
            if (select)
                playing = !playing;
        }
        else if (Mode == "Treasure Hunt")
        {
            if (select)
                clue = Math.Min(clue + 1, clues.Split('\n').Length);
        }
        else
        {
            int width = Mode == "Sliding Tile Puzzle" ? 4 : Mode == "Connect Four" ? 7 : Mode == "Disc Stack Puzzle" ? 3 : 8;
            int count = Mode == "Sliding Tile Puzzle" ? 16 : Mode == "Connect Four" ? 42 : Mode == "Disc Stack Puzzle" ? 3 : 64;
            if (Time.unscaledTime > nextMove && axis.sqrMagnitude > .4f)
            {
                nextMove = Time.unscaledTime + .18f;
                int dx = Mathf.Abs(axis.x) > .5f ? (axis.x > 0 ? 1 : -1) : 0, dy = Mathf.Abs(axis.y) > .5f ? (axis.y > 0 ? -1 : 1) : 0;
                int x = Mathf.Clamp(vrCursor % width + dx, 0, width - 1), y = Mathf.Clamp(vrCursor / width + dy, 0, (count - 1) / width);
                vrCursor = Mathf.Clamp(y * width + x, 0, count - 1);
            }

            if (select && Mode == "Battleship")
            {
                if (PhotonNetwork.InRoom && partner == 0)
                {
                    var peers = PhotonNetwork.CurrentRoom.Players.Values.Where(p => !p.IsLocal && p.CustomProperties.TryGetValue(BattleKey, out var value) && value is string).Take(64).ToArray();
                    if (peers.Length > 0)
                    {
                        vrPeer = vrCursor % peers.Length;
                        int actor = peers[vrPeer].ActorNumber;
                        Reset();
                        partner = actor;
                    }
                }
                else if (partner > 0)
                {
                    if (!ready && RG && fleet.Count(v => v == 1) == 5)
                    {
                        ready = true;
                        myTurn = PhotonNetwork.LocalPlayer.ActorNumber < partner;
                        SendBattle(0, -1, false);
                    }
                    else if (!ready)
                    {
                        if (fleet[vrCursor] == 1)
                            fleet[vrCursor] = 0;
                        else if (fleet.Count(v => v == 1) < 5)
                            fleet[vrCursor] = 1;
                    }
                    else if (remoteReady && myTurn && !networkFinished && pending < 0 && shots[vrCursor] == 0)
                    {
                        pending = vrCursor;
                        SendBattle(1, vrCursor, false);
                    }
                }
                else if (!playing)
                {
                    if (RG && fleet.Count(v => v == 1) == 5)
                        playing = true;
                    else if (fleet[vrCursor] == 1)
                        fleet[vrCursor] = 0;
                    else if (fleet.Count(v => v == 1) < 5)
                        fleet[vrCursor] = 1;
                }
                else if (fleet[vrCursor] < 2)
                {
                    fleet[vrCursor] = fleet[vrCursor] == 1 ? 3 : 2;
                    score++;
                    if (fleet.Count(v => v == 3) == 5)
                    {
                        Status = "Fleet sunk";
                        playing = false;
                    }
                }
            }
            else if (select)
                board.Choose(vrCursor, Mode == "Minesweeper" && RG);
        }

        if (Time.unscaledTime < nextBoard)
            return;
        nextBoard = Time.unscaledTime + .1f;
        var text = new System.Text.StringBuilder(Mode + "\nLeft stick: cursor | RT: select\nBoth grips: reset | RG+RT: flag / ready\n");
        if (Mode == "Snake Arcade")
        {
            text.AppendLine("RT: start / pause | Score " + score);
            for (int y = 11; y >= 0; y--)
            {
                for (int x = 0; x < 12; x++)
                    text.Append(snake.Contains(new Vector2Int(x, y)) ? 'O' : food == new Vector2Int(x, y) ? '+' : '.');
                text.AppendLine();
            }
        }
        else if (Mode == "Breakout Arcade")
        {
            text.AppendLine("RT: start / pause | Lives " + lives + " | Score " + score);
            for (int y = 0; y < 12; y++)
            {
                for (int x = 0; x < 16; x++)
                {
                    bool brick = y < 5 && bricks[y * 8 + x / 2];
                    bool puck = Mathf.Abs(x / 16f - ball.x) < .05f && Mathf.Abs(1 - y / 12f - ball.y) < .08f;
                    bool pad = y == 11 && Mathf.Abs(x / 16f - paddle) < .12f;
                    text.Append(puck ? 'o' : pad ? '=' : brick ? '#' : ' ');
                }

                text.AppendLine();
            }
        }
        else if (Mode == "Treasure Hunt")
        {
            var items = clues.Split('\n');
            text.Append(clue < items.Length ? items[clue] : "Hunt completed");
        }
        else
        {
            int width = Mode == "Sliding Tile Puzzle" ? 4 : Mode == "Connect Four" ? 7 : Mode == "Disc Stack Puzzle" ? 3 : 8;
            int count = Mode == "Sliding Tile Puzzle" ? 16 : Mode == "Connect Four" ? 42 : Mode == "Disc Stack Puzzle" ? 3 : 64;
            if (Mode == "Battleship" && PhotonNetwork.InRoom && partner == 0)
            {
                text.AppendLine("Select an opponent row with the cursor, then RT");
                var peers = PhotonNetwork.CurrentRoom.Players.Values.Where(p => !p.IsLocal && p.CustomProperties.TryGetValue(BattleKey, out var value) && value is string).Take(64).ToArray();
                for (int i = 0; i < peers.Length; i++)
                    text.AppendLine((i == vrCursor % Math.Max(1, peers.Length) ? "> " : "") + peers[i].NickName);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    string cell = Mode == "Battleship" ? (partner > 0 && ready ? shots[i] == 3 ? "X" : shots[i] == 2 ? "o" : "?" : playing ? fleet[i] >= 2 ? fleet[i] == 3 ? "X" : "o" : "?" : fleet[i] == 1 ? "S" : ".") : Mode == "Minesweeper" ? board.Flags[i] ? "F" : board.Revealed[i] ? board.Cells[i] < 0 ? "*" : board.Cells[i].ToString() : "?" : board.Cells[i].ToString();
                    text.Append(i == vrCursor ? "[" + cell + "]" : " " + cell + " ");
                    if (i % width == width - 1)
                        text.AppendLine();
                }

                text.AppendLine(Mode == "Battleship" ? partner > 0 ? ready ? remoteReady ? myTurn ? "Your turn" : "Opponent turn" : "Waiting for ready" : "Place five cells; RG+RT to ready" : Status : board.Message);
            }
        }

        vrBoard.text = text.ToString();
    }

    private void SendBattle(int action, int index, bool hit)
    {
        if (!PhotonNetwork.InRoom || partner <= 0)
            return;
        PhotonNetwork.RaiseEvent(177, new object[] { BattleKey, nonce, ++sendSequence, action, index, hit }, new RaiseEventOptions { TargetActors = new[] { partner } }, SendOptions.SendReliable);
    }

    private void ReceiveBattle(EventData packet)
    {
        if (packet.Code != 177 || packet.Sender != partner || !PhotonNetwork.InRoom || packet.CustomData is not object[] values || values.Length != 6 || values[0] is not string key || key != BattleKey || values[1] is not string session || session.Length != 32 || !session.All(Uri.IsHexDigit) || values[2] is not int sequence || sequence <= receiveSequence || values[3] is not int action || action is < 0 or > 2 || values[4] is not int index || values[5] is not bool hit)
            return;
        var peer = PhotonNetwork.CurrentRoom.GetPlayer(partner);
        if (peer == null || !peer.CustomProperties.TryGetValue(BattleKey, out var consent) || consent is not string activeSession || activeSession != session)
            return;
        if (action == 0)
        {
            if (remoteNonce.Length > 0 && remoteNonce != session)
                return;
            remoteNonce = session;
            receiveSequence = sequence;
            remoteReady = true;
            return;
        }

        if (!ready || !remoteReady || networkFinished || session != remoteNonce || index is < 0 or >= 64)
            return;
        if (action == 1)
        {
            if (myTurn || incomingShots[index])
                return;
            receiveSequence = sequence;
            incomingShots[index] = true;
            bool ownHit = fleet[index] == 1;
            SendBattle(2, index, ownHit);
            myTurn = true;
            if (incomingShots.Select((value, i) => value && fleet[i] == 1).Count(v => v) == 5)
            {
                networkFinished = true;
                Status = "Opponent sank your fleet";
            }
        }
        else if (action == 2 && index == pending)
        {
            receiveSequence = sequence;
            pending = -1;
            shots[index] = hit ? 3 : 2;
            if (hit)
                score++;
            myTurn = false;
            if (score == 5)
            {
                networkFinished = true;
                Status = "You sank the opponent's fleet";
            }
        }
    }

    protected override void Cleanup()
    {
        if (Mode == "Battleship")
        {
            PhotonNetwork.NetworkingClient.EventReceived -= ReceiveBattle;
            if (PhotonNetwork.InRoom)
                PhotonNetwork.LocalPlayer.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { BattleKey, null } });
        }

        base.Cleanup();
    }
}
