// SPDX-License-Identifier: GPL-3.0-only
namespace ChudOS.Mods.Preview;
internal sealed class BoardRules
{
    internal readonly int[] Cells = new int[64];
    internal readonly bool[] Revealed = new bool[64], Flags = new bool[64];
    internal string Mode = "", Message = "";
    internal int Turn = 1, Selected = -1, Moves, Winner;
    private bool seeded;
    internal void Reset(string mode)
    {
        Mode = mode;
        Array.Clear(Cells, 0, 64);
        Array.Clear(Revealed, 0, 64);
        Array.Clear(Flags, 0, 64);
        Turn = 1;
        Selected = -1;
        Moves = Winner = 0;
        seeded = false;
        Message = "Player 1";
        if (mode == "Reversi")
        {
            Cells[27] = Cells[36] = 1;
            Cells[28] = Cells[35] = 2;
        }

        if (mode == "Checkers")
            for (int i = 0; i < 64; i++)
                if ((i / 8 + i % 8) % 2 == 1 && (i / 8 < 3 || i / 8 > 4))
                    Cells[i] = i / 8 < 3 ? 2 : 1;
        if (mode == "Sliding Tile Puzzle")
        {
            for (int i = 0; i < 15; i++)
                Cells[i] = i + 1;
            var r = new Random();
            int empty = 15;
            for (int n = 0; n < 150; n++)
            {
                var near = Neighbors(empty, 4).ToArray();
                int k = near[r.Next(near.Length)];
                Cells[empty] = Cells[k];
                Cells[k] = 0;
                empty = k;
            }
        }

        if (mode == "Disc Stack Puzzle")
        {
            Cells[0] = 3;
            Cells[1] = 2;
            Cells[2] = 1;
            Message = "Select a source peg, then a destination peg";
        }

        if (mode == "Chess Tactics")
        {
            Cells[15] = -4;
            Cells[63] = 6;
            Cells[55] = 4;
            Cells[0] = -6;
            Message = "White to move: capture the hanging rook on h7 with your rook on h2.";
        }
    }

    private static IEnumerable<int> Neighbors(int i, int width)
    {
        int x = i % width, y = i / width;
        if (x > 0)
            yield return i - 1;
        if (x < width - 1)
            yield return i + 1;
        if (y > 0)
            yield return i - width;
        if (y < width - 1)
            yield return i + width;
    }

    internal bool Choose(int index, bool flag = false)
    {
        if (index < 0 || index >= 64 || Winner != 0)
            return false;
        if (Mode == "Connect Four")
            return Drop(index % 7);
        if (Mode == "Minesweeper")
            return Reveal(index, flag);
        if (Mode == "Reversi")
            return Reversi(index);
        if (Mode == "Sliding Tile Puzzle")
        {
            if (index >= 16)
                return false;
            int empty = Array.IndexOf(Cells, 0, 0, 16);
            if (!Neighbors(empty, 4).Contains(index))
                return false;
            Cells[empty] = Cells[index];
            Cells[index] = 0;
            Moves++;
            if (Enumerable.Range(0, 15).All(i => Cells[i] == i + 1))
                Winner = 1;
            return true;
        }

        if (Mode == "Disc Stack Puzzle")
            return Peg(index % 3);
        if (Mode == "Checkers")
            return Checkers(index);
        if (Mode == "Chess Tactics")
            return Tactics(index);
        return false;
    }

    private bool Drop(int column)
    {
        int row = 5;
        while (row >= 0 && Cells[row * 7 + column] != 0)
            row--;
        if (row < 0)
            return false;
        Cells[row * 7 + column] = Turn;
        Moves++;
        foreach (var(dx, dy)in new[]
        {
            (1, 0),
            (0, 1),
            (1, 1),
            (1, -1)
        }

        )
        {
            int count = 1;
            foreach (int sign in new[]
            {
                -1,
                1
            }

            )
                for (int j = 1; j < 4; j++)
                {
                    int x = column + dx * j * sign, y = row + dy * j * sign;
                    if (x < 0 || x > 6 || y < 0 || y > 5 || Cells[y * 7 + x] != Turn)
                        break;
                    count++;
                }

            if (count >= 4)
                Winner = Turn;
        }

        if (Winner == 0 && Moves == 42)
            Winner = 3;
        Next();
        return true;
    }

    private bool Reveal(int i, bool flag)
    {
        if (Revealed[i])
            return false;
        if (flag)
        {
            Flags[i] = !Flags[i];
            return true;
        }

        if (Flags[i])
            return false;
        if (!seeded)
        {
            seeded = true;
            var random = new Random();
            int mines = 0;
            while (mines < 10)
            {
                int n = random.Next(64);
                if (n == i || Cells[n] == -1)
                    continue;
                Cells[n] = -1;
                mines++;
            }

            for (int k = 0; k < 64; k++)
                if (Cells[k] != -1)
                    Cells[k] = Around(k).Count(n => Cells[n] == -1);
        }

        if (Cells[i] == -1)
        {
            Revealed[i] = true;
            Winner = 2;
            Message = "Mine hit";
            return true;
        }

        var queue = new Queue<int>();
        queue.Enqueue(i);
        while (queue.Count > 0)
        {
            int n = queue.Dequeue();
            if (Revealed[n] || Flags[n] || Cells[n] == -1)
                continue;
            Revealed[n] = true;
            if (Cells[n] == 0)
                foreach (int near in Around(n))
                    if (!Revealed[near])
                        queue.Enqueue(near);
        }

        if (Enumerable.Range(0, 64).Count(n => Revealed[n]) == 54)
        {
            Winner = 1;
            Message = "Cleared";
        }

        Moves++;
        return true;
    }

    private static IEnumerable<int> Around(int i)
    {
        for (int y = -1; y <= 1; y++)
            for (int x = -1; x <= 1; x++)
            {
                int xx = i % 8 + x, yy = i / 8 + y;
                if ((x != 0 || y != 0) && xx >= 0 && xx < 8 && yy >= 0 && yy < 8)
                    yield return yy * 8 + xx;
            }
    }

    private List<int> Flips(int i, int side)
    {
        var result = new List<int>();
        if (Cells[i] != 0)
            return result;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                if (dx == 0 && dy == 0)
                    continue;
                var line = new List<int>();
                int x = i % 8 + dx, y = i / 8 + dy;
                while (x >= 0 && x < 8 && y >= 0 && y < 8 && Cells[y * 8 + x] == 3 - side)
                {
                    line.Add(y * 8 + x);
                    x += dx;
                    y += dy;
                }

                if (line.Count > 0 && x >= 0 && x < 8 && y >= 0 && y < 8 && Cells[y * 8 + x] == side)
                    result.AddRange(line);
            }

        return result;
    }

    private bool Reversi(int i)
    {
        var flip = Flips(i, Turn);
        if (flip.Count == 0)
            return false;
        Cells[i] = Turn;
        foreach (int n in flip)
            Cells[n] = Turn;
        Moves++;
        Next();
        if (!Enumerable.Range(0, 64).Any(n => Flips(n, Turn).Count > 0))
        {
            Next();
            if (!Enumerable.Range(0, 64).Any(n => Flips(n, Turn).Count > 0))
            {
                int a = Cells.Count(n => n == 1), b = Cells.Count(n => n == 2);
                Winner = a == b ? 3 : a > b ? 1 : 2;
            }
        }

        return true;
    }

    private bool Peg(int peg)
    {
        if (Selected < 0)
        {
            if (Cells[peg * 8] == 0)
                return false;
            Selected = peg;
            return true;
        }

        if (Selected == peg)
        {
            Selected = -1;
            return false;
        }

        int source = Selected * 8, top = source;
        while (top < source + 7 && Cells[top + 1] != 0)
            top++;
        int dest = peg * 8;
        while (dest < peg * 8 + 7 && Cells[dest] != 0)
            dest++;
        int disc = Cells[top];
        if (dest > peg * 8 && Cells[dest - 1] < disc)
        {
            Message = "A larger disc cannot cover a smaller one";
            return false;
        }

        Cells[dest] = disc;
        Cells[top] = 0;
        Selected = -1;
        Moves++;
        if (Cells[16] == 3 && Cells[17] == 2 && Cells[18] == 1)
        {
            Winner = 1;
            Message = "Solved";
        }

        return true;
    }

    private bool CaptureExists(int side)
    {
        for (int a = 0; a < 64; a++)
            if ((Cells[a] & 3) == side)
                for (int b = 0; b < 64; b++)
                    if (LegalChecker(a, b, true))
                        return true;
        return false;
    }

    private bool LegalChecker(int a, int b, bool capture)
    {
        int piece = Cells[a];
        if (piece == 0 || Cells[b] != 0)
            return false;
        int dx = b % 8 - a % 8, dy = b / 8 - a / 8;
        int length = capture ? 2 : 1;
        if (Math.Abs(dx) != length || Math.Abs(dy) != length)
            return false;
        if (piece < 4 && Math.Sign(dy) != ((piece & 3) == 1 ? -1 : 1))
            return false;
        return !capture || (Cells[(a / 8 + dy / 2) * 8 + a % 8 + dx / 2] != 0 && (Cells[(a / 8 + dy / 2) * 8 + a % 8 + dx / 2] & 3) != (piece & 3));
    }

    private bool Checkers(int i)
    {
        if (Selected < 0)
        {
            if ((Cells[i] & 3) != Turn)
                return false;
            Selected = i;
            return true;
        }

        int a = Selected;
        bool capture = LegalChecker(a, i, true);
        if (!capture && (!LegalChecker(a, i, false) || CaptureExists(Turn)))
        {
            Message = "Choose a legal move; captures are mandatory";
            return false;
        }

        Cells[i] = Cells[a];
        Cells[a] = 0;
        if (capture)
            Cells[(a / 8 + i / 8) / 2 * 8 + (a % 8 + i % 8) / 2] = 0;
        if ((Turn == 1 && i / 8 == 0) || (Turn == 2 && i / 8 == 7))
            Cells[i] = Turn | 4;
        Moves++;
        Selected = i;
        if (!capture || !Enumerable.Range(0, 64).Any(b => LegalChecker(i, b, true)))
        {
            Selected = -1;
            Next();
        }

        if (!Enumerable.Range(0, 64).Any(a => (Cells[a] & 3) == Turn && Enumerable.Range(0, 64).Any(b => LegalChecker(a, b, false) || LegalChecker(a, b, true))))
        {
            Winner = 3 - Turn;
            Message = "Player " + Winner + " wins: opponent has no legal move";
        }

        return true;
    }

    private bool Tactics(int i)
    {
        if (Selected < 0)
        {
            if (Cells[i] != 4)
                return false;
            Selected = i;
            return true;
        }

        int a = Selected;
        if (a % 8 != i % 8 && a / 8 != i / 8)
            return false;
        int step = a / 8 == i / 8 ? Math.Sign(i - a) : 8 * Math.Sign(i - a);
        if (step == 0)
            return false;
        for (int k = a + step; k != i; k += step)
            if (Cells[k] != 0)
                return false;
        if (Cells[i] > 0 || Cells[i] == -6)
            return false;
        if (i != 15)
        {
            Message = "Legal rook line, but the tactic is to capture h7";
            Selected = -1;
            return false;
        }

        Cells[i] = Cells[a];
        Cells[a] = 0;
        Selected = -1;
        Moves++;
        Winner = 1;
        Message = "Tactic solved: Rxh7 wins the hanging rook";
        return true;
    }

    private void Next()
    {
        Turn = 3 - Turn;
        Message = Winner == 0 ? "Player " + Turn : Winner == 3 ? "Draw" : "Player " + Winner + " wins";
    }
}
