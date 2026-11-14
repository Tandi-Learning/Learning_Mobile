using Battleship.Engine.Model;
using Battleship.Engine.Rules;

namespace Battleship.Engine.Tests;

/// <summary>
/// Placement rules from FR-002, FR-003 and FR-024. Fails to compile until FleetLayout and
/// FleetValidator exist (T015, T016).
/// </summary>
public class FleetValidationTests
{
    [Fact]
    public void StandardLayout_IsValid()
    {
        var result = FleetValidator.Validate(TestFleets.Standard());

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
    }

    [Fact]
    public void ShipExtendingPastTheRightEdge_IsOutOfBounds()
    {
        var layout = TestFleets.Standard() with
        {
            Ships = Replace(TestFleets.Standard().Ships, ShipType.Carrier,
                new Ship(ShipType.Carrier, new Coordinate(6, 1), Orientation.Horizontal)),
        };

        var result = FleetValidator.Validate(layout);

        Assert.False(result.IsValid);
        Assert.Equal(PlacementError.OutOfBounds, result.Error);
    }

    [Fact]
    public void ShipExtendingPastTheBottomEdge_IsOutOfBounds()
    {
        var layout = TestFleets.Standard() with
        {
            Ships = Replace(TestFleets.Standard().Ships, ShipType.Battleship,
                new Ship(ShipType.Battleship, new Coordinate(0, 8), Orientation.Vertical)),
        };

        var result = FleetValidator.Validate(layout);

        Assert.False(result.IsValid);
        Assert.Equal(PlacementError.OutOfBounds, result.Error);
    }

    [Fact]
    public void OverlappingShips_AreRejected()
    {
        var layout = TestFleets.Standard() with
        {
            Ships = Replace(TestFleets.Standard().Ships, ShipType.Destroyer,
                new Ship(ShipType.Destroyer, new Coordinate(0, 1), Orientation.Vertical)),
        };

        var result = FleetValidator.Validate(layout);

        Assert.False(result.IsValid);
        Assert.Equal(PlacementError.Overlap, result.Error);
    }

    [Fact]
    public void AdjacentShips_AreLegal()
    {
        // Carrier occupies A1-E1; Destroyer sits directly below it at A2-B2.
        var layout = TestFleets.Standard() with
        {
            Ships = Replace(TestFleets.Standard().Ships, ShipType.Destroyer,
                new Ship(ShipType.Destroyer, new Coordinate(0, 2), Orientation.Horizontal)),
        };

        Assert.True(FleetValidator.Validate(layout).IsValid);
    }

    [Fact]
    public void MissingAShip_IsWrongFleetComposition()
    {
        var layout = TestFleets.Standard() with
        {
            Ships = TestFleets.Standard().Ships.Where(s => s.Type != ShipType.Submarine).ToList(),
        };

        var result = FleetValidator.Validate(layout);

        Assert.False(result.IsValid);
        Assert.Equal(PlacementError.WrongFleetComposition, result.Error);
    }

    [Fact]
    public void DuplicateShipType_IsWrongFleetComposition()
    {
        var ships = TestFleets.Standard().Ships
            .Where(s => s.Type != ShipType.Destroyer)
            .Append(new Ship(ShipType.Cruiser, new Coordinate(4, 9), Orientation.Horizontal))
            .ToList();

        var result = FleetValidator.Validate(new FleetLayout(ships));

        Assert.False(result.IsValid);
        Assert.Equal(PlacementError.WrongFleetComposition, result.Error);
    }

    private static IReadOnlyList<Ship> Replace(IReadOnlyList<Ship> ships, ShipType type, Ship replacement) =>
        ships.Select(s => s.Type == type ? replacement : s).ToList();
}
