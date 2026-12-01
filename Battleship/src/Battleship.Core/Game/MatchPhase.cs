namespace Battleship.Core.Game;

/// <summary>Where a match sits in its lifecycle.</summary>
public enum MatchPhase
{
    /// <summary>The player is still placing the fleet; no shot resolves yet.</summary>
    Placement,

    /// <summary>Waiting for the player to fire.</summary>
    PlayerTurn,

    /// <summary>The computer is choosing and resolving its shot.</summary>
    ComputerTurn,

    /// <summary>A fleet is destroyed; the match reports a winner.</summary>
    Finished,
}
