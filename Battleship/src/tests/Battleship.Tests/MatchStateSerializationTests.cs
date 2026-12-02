using System.Text.Json;
using Battleship.Core.Game;
using Xunit;

namespace Battleship.Tests;

/// <summary>Guards the snapshot shape the saved match is written in.</summary>
public sealed class MatchStateSerializationTests
{
    [Fact]
    public void MatchStateRoundTripsThroughJson()
    {
        DateTimeOffset started = new(2026, 12, 1, 9, 30, 0, TimeSpan.Zero);
        DateTimeOffset finished = started.AddMinutes(12);

        MatchState match = new(
            Difficulty.Hard,
            MatchPhase.Finished,
            7,
            new Board(BoardSide.Player),
            new Board(BoardSide.Computer),
            BoardSide.Player,
            started,
            finished);

        string json = JsonSerializer.Serialize(match);
        MatchState restored = JsonSerializer.Deserialize<MatchState>(json)!;

        Assert.Equal(Difficulty.Hard, restored.Difficulty);
        Assert.Equal(MatchPhase.Finished, restored.Phase);
        Assert.Equal(7, restored.TurnCount);
        Assert.Equal(BoardSide.Player, restored.Winner);
        Assert.Equal(BoardSide.Player, restored.PlayerBoard.Side);
        Assert.Equal(BoardSide.Computer, restored.ComputerBoard.Side);
        Assert.Equal(5, restored.PlayerBoard.Ships.Count);
        Assert.Equal(5, restored.ComputerBoard.Ships.Count);
        Assert.Equal(started, restored.StartedUtc);
        Assert.Equal(finished, restored.FinishedUtc);
    }
}
