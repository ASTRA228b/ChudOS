// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;

namespace ChudOS.Mods.Preview;
internal sealed class RoomBoardState
{
    public int Version = 1, Revision = 0, Turn = 0, Round = 0;
    public string Session = "";
    public double Expires, Start;
    public string Title = "";
    public List<string> Rows = new();
    public Dictionary<int, int> Choices = new();
    public List<int> Actors = new();
    public List<float[]> Points = new();
    internal bool Valid(double now) => Version == 1 && Session != null && Session.Length == 32 && Session.All(Uri.IsHexDigit) && Revision >= 0 && Turn is >= 0 and <= 32 && Round is >= 0 and <= 32 && Rows != null && Rows.Count <= 32 && Rows.All(s => s != null && s.Length <= 96 && CompanionProtocol.Text(s, 96) == s) && Title != null && Title.Length <= 96 && CompanionProtocol.Text(Title, 96) == Title && Choices != null && Choices.Count <= 64 && Choices.All(p => p.Key >= 0 && p.Value is >= 0 and < 32) && Actors != null && Actors.Count <= 32 && Actors.All(a => a >= 0) && Points != null && Points.Count <= 32 && Points.All(p => p != null && p.Length == 3 && p.All(v => CompanionProtocol.Finite(v) && Math.Abs(v) < 10000)) && Expires > now && Expires < now + 900 && !double.IsNaN(Start) && !double.IsInfinity(Start) && Start >= 0;
}
