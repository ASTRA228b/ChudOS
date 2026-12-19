// SPDX-License-Identifier: GPL-3.0-only
using ChudOS.Libraries;
using ChudOS.Stuff;

namespace ChudOS.Mods.Preview;
internal sealed partial class GamePreview
{
    [MenuButton("Disc Stack Puzzle", ButtonType.Toggle, Category = "Fun", Order = 4044, runOption = RunOption.Once, Description = "Preview. Move size-ordered discs between pegs with legal-move validation.")]
    public static void Start44() => Enable<GamePreview>("Disc Stack Puzzle");
    [MenuDisable("Disc Stack Puzzle")]
    public static void Stop44() => Disable("Disc Stack Puzzle");
    [MenuButton("Sliding Tile Puzzle", ButtonType.Toggle, Category = "Fun", Order = 4045, runOption = RunOption.Once, Description = "Preview. Slide adjacent numbered tiles into an empty cell and validate completion.")]
    public static void Start45() => Enable<GamePreview>("Sliding Tile Puzzle");
    [MenuDisable("Sliding Tile Puzzle")]
    public static void Stop45() => Disable("Sliding Tile Puzzle");
    [MenuButton("Connect Four", ButtonType.Toggle, Category = "Fun", Order = 4046, runOption = RunOption.Once, Description = "Preview. Drop pieces into columns with turn handling and four-in-a-row detection.")]
    public static void Start46() => Enable<GamePreview>("Connect Four");
    [MenuDisable("Connect Four")]
    public static void Stop46() => Disable("Connect Four");
    [MenuButton("Reversi", ButtonType.Toggle, Category = "Fun", Order = 4047, runOption = RunOption.Once, Description = "Preview. Validate moves, flip bounded lines and score a complete board.")]
    public static void Start47() => Enable<GamePreview>("Reversi");
    [MenuDisable("Reversi")]
    public static void Stop47() => Disable("Reversi");
    [MenuButton("Minesweeper", ButtonType.Toggle, Category = "Fun", Order = 4048, runOption = RunOption.Once, Description = "Preview. Generate seeded boards with safe first reveal, flags and flood reveal.")]
    public static void Start48() => Enable<GamePreview>("Minesweeper");
    [MenuDisable("Minesweeper")]
    public static void Stop48() => Disable("Minesweeper");
    [MenuButton("Checkers", ButtonType.Toggle, Category = "Fun", Order = 4049, runOption = RunOption.Once, Description = "Preview. Validate diagonals, mandatory captures, kinging and game end.")]
    public static void Start49() => Enable<GamePreview>("Checkers");
    [MenuDisable("Checkers")]
    public static void Stop49() => Disable("Checkers");
    [MenuButton("Chess Tactics", ButtonType.Toggle, Category = "Fun", Order = 4050, runOption = RunOption.Once, Description = "Preview. Play original authored legal tactical positions with move validation and a solution tree.")]
    public static void Start50() => Enable<GamePreview>("Chess Tactics");
    [MenuDisable("Chess Tactics")]
    public static void Stop50() => Disable("Chess Tactics");
    [MenuButton("Battleship", ButtonType.Toggle, Category = "Fun", Order = 4051, runOption = RunOption.Once, Description = "Preview. Place hidden fleets and exchange bounded shot results in an opt-in two-player session.")]
    public static void Start51() => Enable<GamePreview>("Battleship");
    [MenuDisable("Battleship")]
    public static void Stop51() => Disable("Battleship");
    [MenuButton("Snake Arcade", ButtonType.Toggle, Category = "Fun", Order = 4052, runOption = RunOption.Once, Description = "Preview. Control a grid snake with food, collision and session scoring.")]
    public static void Start52() => Enable<GamePreview>("Snake Arcade");
    [MenuDisable("Snake Arcade")]
    public static void Stop52() => Disable("Snake Arcade");
    [MenuButton("Breakout Arcade", ButtonType.Toggle, Category = "Fun", Order = 4053, runOption = RunOption.Once, Description = "Preview. Control a paddle, destroy brick layouts and track lives and score.")]
    public static void Start53() => Enable<GamePreview>("Breakout Arcade");
    [MenuDisable("Breakout Arcade")]
    public static void Stop53() => Disable("Breakout Arcade");
    [MenuButton("Treasure Hunt", ButtonType.Toggle, Category = "Fun", Order = 4054, runOption = RunOption.Once, Description = "Preview. Author clue sequences and track voluntary participants' completed objectives.")]
    public static void Start54() => Enable<GamePreview>("Treasure Hunt");
    [MenuDisable("Treasure Hunt")]
    public static void Stop54() => Disable("Treasure Hunt");
}
