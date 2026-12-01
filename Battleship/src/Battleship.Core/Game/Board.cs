namespace Battleship.Core.Game;

/// <summary>What one cell of a board shows, derived from its ships and shots.</summary>
public enum CellState
{
    /// <summary>An untouched ship cell on the enemy board; its contents stay hidden.</summary>
    Concealed,

    /// <summary>An untouched ship cell on the player's own board.</summary>
    Ship,

    /// <summary>A shot that hit nothing.</summary>
    Miss,

    /// <summary>A hit on a ship that is still afloat.</summary>
    Hit,

    /// <summary>A hit on a ship whose every cell has been hit.</summary>
    Sunk,
}

/// <summary>
/// One side's 10x10 board: its five ships and every shot fired at it. Cell display state is
/// always derived from those two lists, never stored.
/// </summary>
public sealed class Board(BoardSide side)
{
    private readonly List<Shot> shots = [];

    /// <summary>Rows and columns on a board.</summary>
    public const int Size = Coordinate.BoardSize;

    /// <summary>Side this board belongs to.</summary>
    public BoardSide Side { get; } = side;

    /// <summary>The fleet, one ship of each kind.</summary>
    public IReadOnlyList<Ship> Ships { get; } = [.. Enum.GetValues<ShipKind>().Select(kind => new Ship(kind))];

    /// <summary>Every shot fired at this board, oldest first.</summary>
    public IReadOnlyList<Shot> Shots => shots;

    /// <summary>True while a ship of this board has been hit without being sunk.</summary>
    public bool HasUnresolvedHit => Ships.Any(ship => ship.IsPlaced && !ship.IsSunk && ship.Hits.Count > 0);

    /// <summary>The state a cell is shown in.</summary>
    public CellState CellStateAt(Coordinate cell)
    {
        CellState state = Side == BoardSide.Computer ? CellState.Concealed : CellState.Ship;

        if (TryGetShot(cell, out Shot shot))
        {
            state = shot.Outcome == ShotOutcome.Miss ? CellState.Miss : CellState.Hit;
        }

        if (TryGetShipAt(cell, out Ship? ship) && ship!.IsSunk)
        {
            state = CellState.Sunk;
        }

        return state;
    }

    /// <summary>True when a shot has already been fired at the cell.</summary>
    public bool IsTargeted(Coordinate cell)
    {
        return TryGetShot(cell, out _);
    }

    /// <summary>Finds the ship occupying a cell, whether it is undefined or sunk.</summary>
    public bool TryGetShipAt(Coordinate cell, out Ship? ship)
    {
        foreach (Ship candidate in Ships)
        {
            if (candidate.IsPlaced && candidate.Cells.Contains(cell))
            {
                ship = candidate;
                return true;
            }
        }

        ship = null;
        return false;
    }

    /// <summary>
    /// Appends a shot. Refused when the cell was already targeted or the order does not
    /// follow the last shot, so a cell is never targeted twice.
    /// </summary>
    /// <returns>True when the shot was added.</returns>
    public bool AddShot(Shot shot)
    {
        if (IsTargeted(shot.Target) || (shots.Count > 0 && shot.Order <= shots[^1].Order))
        {
            return false;
        }

        shots.Add(shot);
        return true;
    }

    private bool TryGetShot(Coordinate cell, out Shot shot)
    {
        foreach (Shot candidate in shots)
        {
            if (candidate.Target == cell)
            {
                shot = candidate;
                return true;
            }
        }

        shot = default;
        return false;
    }
}
