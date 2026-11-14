using Battleship.Engine.Model;

namespace Battleship.Engine.Tests;

/// <summary>
/// Foundational contract tests for T009. They must fail to compile until the model types exist
/// (T010-T015): that is the red step required by constitution Principle IV.
/// </summary>
public class CoordinateTests
{
    [Fact]
    public void ToNotation_UsesLettersForColumnsAndOneBasedRows()
    {
        Assert.Equal("A1", new Coordinate(0, 1).ToNotation());
        Assert.Equal("C7", new Coordinate(2, 7).ToNotation());
        Assert.Equal("J10", new Coordinate(9, 10).ToNotation());
    }

    [Theory]
    [InlineData("A1", 0, 1)]
    [InlineData("J10", 9, 10)]
    [InlineData("E5", 4, 5)]
    public void TryParse_ReadsNotationBack(string notation, int column, int row)
    {
        Assert.True(Coordinate.TryParse(notation, out var parsed));
        Assert.Equal(new Coordinate(column, row), parsed);
    }

    [Theory]
    [InlineData("K1")]
    [InlineData("A0")]
    [InlineData("A11")]
    [InlineData("")]
    [InlineData("11A")]
    public void TryParse_RejectsAnythingOutsideTheBoard(string notation)
    {
        Assert.False(Coordinate.TryParse(notation, out _));
    }

    [Fact]
    public void Equality_IsByColumnAndRow()
    {
        Assert.Equal(new Coordinate(2, 7), new Coordinate(2, 7));
        Assert.NotEqual(new Coordinate(2, 7), new Coordinate(2, 8));
        Assert.Single(new HashSet<Coordinate> { new(2, 7), new(2, 7) });
    }
}

public class ShipTests
{
    [Theory]
    [InlineData(ShipType.Carrier, 5)]
    [InlineData(ShipType.Battleship, 4)]
    [InlineData(ShipType.Cruiser, 3)]
    [InlineData(ShipType.Submarine, 3)]
    [InlineData(ShipType.Destroyer, 2)]
    public void Lengths_MatchTheClassicFleet(ShipType type, int expectedLength)
    {
        Assert.Equal(expectedLength, type.Length());
    }

    [Fact]
    public void Cells_ExtendAlongTheOrientation()
    {
        var horizontal = new Ship(ShipType.Cruiser, new Coordinate(0, 1), Orientation.Horizontal);
        var vertical = new Ship(ShipType.Cruiser, new Coordinate(0, 1), Orientation.Vertical);

        Assert.Equal(
            [new Coordinate(0, 1), new Coordinate(1, 1), new Coordinate(2, 1)],
            horizontal.Cells);
        Assert.Equal(
            [new Coordinate(0, 1), new Coordinate(0, 2), new Coordinate(0, 3)],
            vertical.Cells);
    }

    [Fact]
    public void NewShip_StartsAfloatAndUnhit()
    {
        var ship = new Ship(ShipType.Destroyer, new Coordinate(4, 4), Orientation.Horizontal);

        Assert.Empty(ship.Hits);
        Assert.False(ship.IsSunk);
    }

    [Fact]
    public void Hit_ReturnsANewShipAndLeavesTheOriginalUntouched()
    {
        var ship = new Ship(ShipType.Destroyer, new Coordinate(4, 4), Orientation.Horizontal);

        var hit = ship.Hit(new Coordinate(4, 4));

        Assert.Empty(ship.Hits);
        Assert.Equal([new Coordinate(4, 4)], hit.Hits);
        Assert.NotSame(ship, hit);
    }

    [Fact]
    public void Hit_OnACellOutsideTheShip_IsRejected()
    {
        var ship = new Ship(ShipType.Destroyer, new Coordinate(4, 4), Orientation.Horizontal);

        Assert.Throws<ArgumentException>(() => ship.Hit(new Coordinate(0, 1)));
    }

    [Fact]
    public void RepeatedHitOnTheSameCell_ChangesNothing()
    {
        var ship = new Ship(ShipType.Destroyer, new Coordinate(4, 4), Orientation.Horizontal)
            .Hit(new Coordinate(4, 4));

        var again = ship.Hit(new Coordinate(4, 4));

        Assert.Equal(ship.Hits, again.Hits);
    }

    [Fact]
    public void IsSunk_OnlyWhenEveryCellIsHit()
    {
        var ship = new Ship(ShipType.Destroyer, new Coordinate(4, 4), Orientation.Horizontal);
        var firstCell = ship.Hit(ship.Cells[0]);

        Assert.False(firstCell.IsSunk);

        var allCells = ship.Cells.Aggregate(ship, (current, cell) => current.Hit(cell));

        Assert.True(allCells.IsSunk);
        Assert.Equal(ship.Cells.Count, allCells.Hits.Count);
    }
}

public class BoardTests
{
    [Fact]
    public void AllSunk_IsFalseWhileAnyShipFloats()
    {
        var board = new Board(Side.Player, TestFleets.StandardShips(), []);

        Assert.False(board.AllSunk);
    }

    [Fact]
    public void AllSunk_IsTrueOnlyWhenEveryShipIsSunk()
    {
        var sunkShips = TestFleets.StandardShips().Select(TestFleets.Sink).ToList();

        var board = new Board(Side.Player, sunkShips, []);

        Assert.True(board.AllSunk);
    }

    [Fact]
    public void RemainingShips_CountsShipsStillAfloat()
    {
        var ships = TestFleets.StandardShips().ToList();
        ships[0] = TestFleets.Sink(ships[0]);

        var board = new Board(Side.Player, ships, []);

        Assert.Equal(4, board.RemainingShips);
    }

    [Fact]
    public void WasFiredAt_ChecksTheFiredAtSet()
    {
        var board = new Board(Side.Ai, TestFleets.StandardShips(), new HashSet<Coordinate> { new(3, 3) });

        Assert.True(board.WasFiredAt(new Coordinate(3, 3)));
        Assert.False(board.WasFiredAt(new Coordinate(3, 4)));
    }
}

internal static class TestFleets
{
    /// <summary>The five classic ships in a legal, in-bounds, non-overlapping layout.</summary>
    internal static IReadOnlyList<Ship> StandardShips() =>
    [
        new Ship(ShipType.Carrier, new Coordinate(0, 1), Orientation.Horizontal),
        new Ship(ShipType.Battleship, new Coordinate(0, 3), Orientation.Horizontal),
        new Ship(ShipType.Cruiser, new Coordinate(0, 5), Orientation.Horizontal),
        new Ship(ShipType.Submarine, new Coordinate(0, 7), Orientation.Horizontal),
        new Ship(ShipType.Destroyer, new Coordinate(0, 9), Orientation.Horizontal),
    ];

    internal static FleetLayout Standard() => new(StandardShips());

    /// <summary>Hits every cell of a ship, by construction — no direct Hits assignment.</summary>
    internal static Ship Sink(Ship ship) => ship.Cells.Aggregate(ship, (current, cell) => current.Hit(cell));
}
