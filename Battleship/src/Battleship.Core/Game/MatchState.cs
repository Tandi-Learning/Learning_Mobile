using System.Text.Json.Serialization;

namespace Battleship.Core.Game;

/// <summary>
/// One match in progress: both fleets, the difficulty it is played at and how far it
/// has got. The boards own the ships and shots; this type owns the score line.
/// </summary>
public sealed class MatchState
{
    /// <summary>Version of the saved snapshot shape, so an older save can be recognised.</summary>
    public const int SchemaVersion = 1;

    /// <summary>Starts a fresh match that has not been shot at yet.</summary>
    public MatchState(Difficulty difficulty, Board playerBoard, Board computerBoard)
        : this(difficulty, MatchPhase.PlayerTurn, 0, playerBoard, computerBoard, null, DateTimeOffset.UtcNow, null)
    {
    }

    /// <summary>
    /// Rebuilds a match from a saved snapshot. Only <see cref="System.Text.Json"/> needs
    /// this overload; the game moves the score line through <see cref="GameEngine"/>.
    /// </summary>
    [JsonConstructor]
    public MatchState(
        Difficulty difficulty,
        MatchPhase phase,
        int turnCount,
        Board playerBoard,
        Board computerBoard,
        BoardSide? winner,
        DateTimeOffset? startedUtc,
        DateTimeOffset? finishedUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(turnCount);

        Difficulty = difficulty;
        Phase = phase;
        TurnCount = turnCount;
        PlayerBoard = playerBoard;
        ComputerBoard = computerBoard;
        Winner = winner;
        StartedUtc = startedUtc;
        FinishedUtc = finishedUtc;
    }

    /// <summary>Skill level of the computer, fixed once the match starts.</summary>
    public Difficulty Difficulty { get; }

    /// <summary>Where the match sits in its lifecycle.</summary>
    public MatchPhase Phase { get; internal set; }

    /// <summary>Completed player shots, shown as <c>Turn N</c>.</summary>
    public int TurnCount { get; internal set; }

    /// <summary>The player's own fleet, always visible.</summary>
    public Board PlayerBoard { get; }

    /// <summary>The enemy fleet, concealed until a cell is hit.</summary>
    public Board ComputerBoard { get; }

    /// <summary>Surviving side; <c>null</c> until <see cref="Phase"/> is <see cref="MatchPhase.Finished"/>.</summary>
    public BoardSide? Winner { get; internal set; }

    /// <summary>When the match began, in UTC.</summary>
    public DateTimeOffset? StartedUtc { get; }

    /// <summary>When the match ended, in UTC; <c>null</c> while it is unfinished.</summary>
    public DateTimeOffset? FinishedUtc { get; internal set; }
}
