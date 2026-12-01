namespace Battleship.Core.Game;

/// <summary>
/// One shot fired at a board. The outcome is final and never revised, and the order
/// is monotonic within a match.
/// </summary>
/// <param name="Target">Cell that was fired at, untargeted before this shot.</param>
/// <param name="By">Side that fired.</param>
/// <param name="Outcome">Result of the shot, recorded once.</param>
/// <param name="Order">Position of the shot in the match, counting from 1.</param>
public readonly record struct Shot(Coordinate Target, BoardSide By, ShotOutcome Outcome, int Order);
