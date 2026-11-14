using Battleship.Engine.Model;
using Battleship.Engine.Serialization;

namespace Battleship.Engine.Tests;

/// <summary>
/// State round-trip from AC-2 / contracts/state-schema.json. Fails to compile until GameState and
/// GameStateSerializer exist (T014, T020).
/// </summary>
public class SerializationTests
{
    [Fact]
    public void SchemaVersion_IsOne()
    {
        Assert.Equal(1, GameStateSerializer.SchemaVersion);
    }

    [Fact]
    public void FreshMatch_RoundTripsWithoutLosingAnything()
    {
        var state = TestStates.InProgress(seed: 1234);

        var restored = GameStateSerializer.Deserialize(GameStateSerializer.Serialize(state));

        Assert.Equal(state.Seed, restored.Seed);
        Assert.Equal(state.Status, restored.Status);
        Assert.Equal(state.Turn, restored.Turn);
        Assert.Equal(state.PlayerBoard.Ships.Count, restored.PlayerBoard.Ships.Count);
        Assert.Equal(state.AiBoard.Ships.Count, restored.AiBoard.Ships.Count);
        Assert.Empty(restored.Shots);
    }

    [Fact]
    public void MidMatchState_RoundTripsShotHistoryAndHits()
    {
        var state = TestStates.MidMatch();

        var json = GameStateSerializer.Serialize(state);
        var restored = GameStateSerializer.Deserialize(json);

        Assert.Equal(json, GameStateSerializer.Serialize(restored));
        Assert.Equal(state.Shots.Count, restored.Shots.Count);
        Assert.Equal(state.Shots.Select(s => s.Sequence), restored.Shots.Select(s => s.Sequence));
        Assert.Equal(state.Shots.Select(s => s.Target), restored.Shots.Select(s => s.Target));
        Assert.Equal(state.PlayerBoard.FiredAt, restored.PlayerBoard.FiredAt);
        Assert.Equal(state.AiBoard.FiredAt, restored.AiBoard.FiredAt);
        Assert.Equal(
            state.AiBoard.Ships.Single(s => s.Type == ShipType.Destroyer).Hits,
            restored.AiBoard.Ships.Single(s => s.Type == ShipType.Destroyer).Hits);
    }

    [Fact]
    public void SerializedPayload_CarriesSchemaVersion()
    {
        var json = GameStateSerializer.Serialize(TestStates.InProgress(seed: 7));

        Assert.Contains("\"schemaVersion\"", json);
        Assert.Contains("\"seed\":7", json);
    }

    [Fact]
    public void UnknownSchemaVersion_IsRejected()
    {
        var json = GameStateSerializer.Serialize(TestStates.InProgress(seed: 7))
            .Replace("\"schemaVersion\":1", "\"schemaVersion\":99");

        Assert.Throws<NotSupportedException>(() => GameStateSerializer.Deserialize(json));
    }
}

internal static class TestStates
{
    internal static GameState InProgress(int seed) => new(
        Seed: seed,
        Status: GameStatus.InProgress,
        Turn: Side.Player,
        PlayerBoard: new Board(Side.Player, TestFleets.Standard().Ships, []),
        AiBoard: new Board(Side.Ai, TestFleets.Standard().Ships, []),
        Shots: []);

    internal static GameState MidMatch()
    {
        var playerShips = TestFleets.Standard().Ships.ToList();
        var aiShips = TestFleets.Standard().Ships.ToList();

        var aiDestroyer = aiShips.Single(s => s.Type == ShipType.Destroyer);
        aiShips[aiShips.IndexOf(aiDestroyer)] = aiDestroyer.Hit(new Coordinate(0, 9));

        var shots = new List<Shot>
        {
            new(Target: new Coordinate(0, 9), FiredBy: Side.Player, Outcome: ShotOutcome.Hit, Sequence: 1),
            new(Target: new Coordinate(5, 5), FiredBy: Side.Ai, Outcome: ShotOutcome.Miss, Sequence: 2),
            new(Target: new Coordinate(1, 9), FiredBy: Side.Player, Outcome: ShotOutcome.HitAndSank(ShipType.Destroyer), Sequence: 3),
        };

        return new GameState(
            Seed: 99,
            Status: GameStatus.InProgress,
            Turn: Side.Ai,
            PlayerBoard: new Board(Side.Player, playerShips, new HashSet<Coordinate> { new(5, 5) }),
            AiBoard: new Board(Side.Ai, aiShips, new HashSet<Coordinate> { new(0, 9), new(1, 9) }),
            Shots: shots);
    }
}
