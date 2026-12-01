namespace Battleship.Core.Game;

/// <summary>The final result of a single shot, recorded once and never revised.</summary>
public enum ShotOutcome
{
    /// <summary>Water; no ship occupies the target.</summary>
    Miss,

    /// <summary>A ship occupies the target but is still afloat.</summary>
    Hit,

    /// <summary>The target was the last afloat cell of its ship.</summary>
    Sunk,
}
