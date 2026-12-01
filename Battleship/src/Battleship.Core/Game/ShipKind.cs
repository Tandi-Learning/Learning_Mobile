namespace Battleship.Core.Game;

/// <summary>The five ship kinds in a fleet. A fleet holds exactly one of each.</summary>
public enum ShipKind
{
    /// <summary>Five cells, the longest ship.</summary>
    Carrier,

    /// <summary>Four cells.</summary>
    Battleship,

    /// <summary>Three cells.</summary>
    Cruiser,

    /// <summary>Three cells, the same length as the Cruiser.</summary>
    Submarine,

    /// <summary>Two cells, the shortest ship.</summary>
    Destroyer
}

/// <summary>The length that belongs to each <see cref="ShipKind"/>.</summary>
public static class ShipKindExtensions
{
    /// <summary>Number of cells the kind occupies on the board.</summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not a defined kind.</exception>
    public static int Length(this ShipKind kind)
    {
        return kind switch
        {
            ShipKind.Carrier => 5,
            ShipKind.Battleship => 4,
            ShipKind.Cruiser => 3,
            ShipKind.Submarine => 3,
            ShipKind.Destroyer => 2,
            _ => throw new ArgumentOutOfRangeException(nameof(kind), kind, "Unknown ship kind."),
        };
    }
}
