namespace Battleship.Core.Game;

/// <summary>
/// One ship of a fleet: a kind, an orientation and an anchor cell. It is only placed
/// once an anchor and orientation put every one of its cells on the board.
/// </summary>
public sealed class Ship
{
    private readonly HashSet<Coordinate> hits = [];

    public Ship(ShipKind kind)
    {
        Kind = kind;
        Length = kind.Length();
        Cells = [];
    }

    /// <summary>Kind of ship, which fixes its length.</summary>
    public ShipKind Kind { get; }

    /// <summary>Number of cells the ship occupies, from <see cref="ShipKindExtensions.Length"/>.</summary>
    public int Length { get; }

    /// <summary>Direction the ship runs from <see cref="Anchor"/>.</summary>
    public Orientation Orientation { get; private set; }

    /// <summary>Top-left cell of the ship; meaningful only while <see cref="IsPlaced"/> is true.</summary>
    public Coordinate Anchor { get; private set; }

    /// <summary>Cells the ship occupies, empty until it is placed.</summary>
    public IReadOnlyList<Coordinate> Cells { get; private set; }

    /// <summary>The hit cells, always a subset of <see cref="Cells"/>.</summary>
    public IReadOnlySet<Coordinate> Hits => hits;

    /// <summary>True once an anchor and orientation place every cell on the board.</summary>
    public bool IsPlaced { get; private set; }

    /// <summary>True when every cell of a placed ship has been hit.</summary>
    public bool IsSunk => IsPlaced && hits.Count == Length;

    /// <summary>
    /// Places the ship from its anchor and orientation. No hits are kept, so this is
    /// the way a ship is moved or turned.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">A cell of the ship would leave the board.</exception>
    public void Place(Coordinate anchor, Orientation orientation)
    {
        IReadOnlyList<Coordinate> cells = BuildCells(anchor, orientation);

        Anchor = anchor;
        Orientation = orientation;
        Cells = cells;
        IsPlaced = true;
        hits.Clear();
    }

    /// <summary>Turns a placed ship around its own anchor, which stays put.</summary>
    /// <exception cref="InvalidOperationException">The ship is not placed.</exception>
    /// <exception cref="ArgumentOutOfRangeException">The turned ship would leave the board.</exception>
    public void Rotate()
    {
        if (!IsPlaced)
        {
            throw new InvalidOperationException("The ship is not placed.");
        }

        Orientation flipped = Orientation == Orientation.Horizontal
            ? Orientation.Vertical
            : Orientation.Horizontal;

        Place(Anchor, flipped);
    }

    /// <summary>Takes a placed ship off the board and forgets its hits.</summary>
    public void Remove()
    {
        IsPlaced = false;
        Cells = [];
        hits.Clear();
    }

    /// <summary>
    /// Records a hit on one of the ship's cells. The game engine owns this call; the
    /// screen only reads <see cref="Hits"/>.
    /// </summary>
    /// <returns>True when the cell belongs to the ship and was not hit before.</returns>
    public bool RegisterHit(Coordinate target)
    {
        if (!IsPlaced || !Cells.Contains(target))
        {
            return false;
        }

        return hits.Add(target);
    }

    private Coordinate[] BuildCells(Coordinate anchor, Orientation orientation)
    {
        Coordinate[] cells = new Coordinate[Length];

        for (int offset = 0; offset < Length; offset++)
        {
            cells[offset] = orientation == Orientation.Horizontal
                ? new Coordinate(anchor.Row, anchor.Column + offset)
                : new Coordinate(anchor.Row + offset, anchor.Column);
        }

        return cells;
    }
}
