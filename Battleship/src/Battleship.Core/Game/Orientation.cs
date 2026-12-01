namespace Battleship.Core.Game;

/// <summary>The direction a ship runs from its anchor cell.</summary>
public enum Orientation
{
    /// <summary>Towards higher column indexes, left to right on screen.</summary>
    Horizontal,

    /// <summary>Towards higher row indexes, top to bottom on screen.</summary>
    Vertical,
}
