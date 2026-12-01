namespace Battleship.Core.Game;

/// <summary>The computer opponent's skill level, chosen when a match starts.</summary>
public enum Difficulty
{
    /// <summary>Uniform random shots that ignore earlier hits.</summary>
    Normal,

    /// <summary>Reuses hits and sinks damaged ships instead of shooting at random.</summary>
    Hard,
}
