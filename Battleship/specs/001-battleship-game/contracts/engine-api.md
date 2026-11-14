# Contract: `Battleship.Engine` public API

**Feature**: `001-battleship-game` | **Date**: 2026-11-13

This is the surface the MAUI app and the tests may call. It is the contract AC-1 and AC-3 depend on:
the UI cannot reach inside a board, and the AI consumes the same entry point a remote opponent would.

## Namespace `Battleship.Engine.Rules`

```csharp
public interface ITurnEngine
{
    // Starts a match. The player's layout is validated; the AI fleet is then generated from the seed.
    GameState StartMatch(FleetLayout playerLayout, int seed);

    // Applies one shooting intent for the side whose turn it is. Pure: returns new state + events.
    TurnResult ApplyShot(GameState state, Coordinate target);

    // The AI plays its turn through this. Only used while state.Turn == Ai.
    TurnResult ApplyOpponentTurn(GameState state, IOpponent opponent, IRandomSource random);

    // Abandons an in-progress match. Returns Abandoned state, no result recorded.
    GameState Abandon(GameState state);
}

public sealed record TurnResult(GameState State, IReadOnlyList<GameEvent> Events);
```

### Postconditions (all methods)

1. The input `state` is never mutated (immutable records + `IReadOnly*` collections).
2. A rejected intent returns `TurnResult` with the **same** state and an `Events` list of exactly one
   `IntentRejected(reason)` event; no turn is consumed (FR-008, SC-003).
3. `Events` is ordered and replayable: the same input state, target and seed always yield the same
   list (Principle II).
4. `StartMatch` throws `ArgumentException` only for an invalid `FleetLayout`; the app validates
   placement first so the user sees a reason code rather than an exception (FR-024).

### `GameEvent` variants

| Event | When | Consumers |
|---|---|---|
| `ShotResolved(FiredBy side, Coordinate target, ShotOutcome outcome)` | every accepted shot (FR-009) | board markers, status line (FR-019) |
| `ShipSunk(ShipType type, side owner)` | last section of a ship goes (FR-004) | roster (FR-018), status line |
| `TurnChanged(side next)` | after every resolved shot (FR-007) | input lock (FR-020) |
| `MatchEnded(MatchResult result)` | `Victory` or `Defeat` (FR-021) | result screen |
| `IntentRejected(RejectionReason reason)` | out of turn, already fired, match over (FR-008) | optional diagnostics only |

## Namespace `Battleship.Engine.Placement`

Placement is a first-class engine capability, not view code: what counts as a legal position is a
rule (Principle I), and the placement screen only forwards gestures (FR-022).

The model is **sequential with a pending ship**: the player takes the next unplaced ship, drops it on
the board, moves and rotates it until it is right, then confirms. Confirming commits it to the draft
and advances to the next ship. See research D11.

```csharp
public interface IFleetPlacement
{
    // Takes the next unplaced ship and returns it as pending at a default legal origin.
    // Throws InvalidOperationException when every ship is already placed.
    PendingPlacement Begin(FleetDraft draft);

    // Manipulation of the pending ship. Each returns a NEW PendingPlacement; illegal intents return
    // the previous position with Error set, never throw.
    PendingPlacement Move(PendingPlacement pending, Coordinate origin);
    PendingPlacement Rotate(PendingPlacement pending);

    // Commits the pending ship onto the draft. Refused while Error is set.
    PlacementResult Confirm(PendingPlacement pending);

    // Drops the pending ship; the draft is unchanged and the ship stays unplaced.
    PlacementResult Cancel(PendingPlacement pending);

    PlacementResult Randomize(FleetDraft draft, IRandomSource random);

    // Empties the draft so placement can start over from the Carrier.
    PlacementResult Clear(FleetDraft draft);

    // Throws InvalidOperationException when the draft is incomplete or illegal.
    FleetLayout ToLayout(FleetDraft draft);
}

public sealed record FleetDraft(IReadOnlyList<Ship> Placed);
public sealed record PendingPlacement(FleetDraft Draft, Ship Ship, PlacementError? Error);
public sealed record PlacementResult(FleetDraft Draft, PlacementError? Error, IReadOnlyList<ShipType> Missing);
```

### Postconditions

1. **No mutation**: every call returns a new value; the input draft or pending placement is untouched,
   so undo is simply the previous value (Principle II).
2. **Sequential order**: `Begin` selects the first ship type missing from `Draft.Placed`, in fleet
   order Carrier → Battleship → Cruiser → Submarine → Destroyer. No ship can be skipped (FR-022).
3. **Illegal manipulation leaves the position unchanged**: `Move`/`Rotate` past the edge or onto a
   placed ship return the same ship position with `Error = OutOfBounds` or `Overlap` (FR-003, SC-003).
4. **Confirmed ships are protected**: a pending ship may overlap nothing, and once confirmed its cells
   are occupied for every later ship; `Move`/`Rotate` never touch an already-confirmed ship.
5. **`Confirm` is the only commit point**: it returns a draft containing the ship, with `Missing`
   updated, and `Error = null`. Calling it while `Error` is set returns the unchanged draft with that
   same error — the UI's Confirm control is disabled in that state anyway (FR-024).
6. **`Cancel` loses nothing else**: the draft is returned unchanged and the cancelled type becomes the
   next pending ship on the following `Begin`.
7. **`Rotate`** toggles Horizontal ↔ Vertical around the current origin; it never shifts the ship to
   make the rotation fit (D11). The UI offers a retry after a rejection.
8. **`ToLayout`** is the only path to a `FleetLayout` and only succeeds for complete, legal drafts;
   until then the start action stays unavailable (FR-024).
9. **`Randomize`** fills only the ships still missing, from the injected source (FR-023, Principle II).
10. **No legal origin**: if `Begin` cannot find any legal position for the next ship, it returns a
    pending placement with `Error = OutOfBounds` instead of throwing. Reaching this needs a board
    fragmented into runs shorter than the ship, which five ships of 17 total cells cannot do on 100
    cells, but the branch exists so the screen can offer `Reset` (via `Clear`) or `Randomise` rather
    than fail. The draft is never discarded automatically: the player chooses.

## Namespace `Battleship.Engine.Opponents`

```csharp
public interface IOpponent
{
    // Chooses one un-fired coordinate. view exposes fired cells only — never un-hit ships (FR-017).
    Coordinate ChooseShot(OpponentView view, IRandomSource random);
}

public sealed record OpponentView(int BoardSize, IReadOnlySet<Coordinate> FiredAt,
                                  IReadOnlyList<Shot> MyShots);
```

`AiOpponent` is the only v1 implementation. It must pick from `FiredAt`'s complement (FR-012) and
must not read anything outside `OpponentView`. A future `RemoteOpponent` implements the same
interface; no code above this interface changes (AC-3).

## Namespace `Battleship.Engine.Random`

```csharp
public interface IRandomSource
{
    int Next(int maxExclusive);
}

public static class RandomSources
{
    public static IRandomSource Seeded(int seed);
}
```

## Namespace `Battleship.Engine.Serialization`

```csharp
public static class GameStateSerializer
{
    public static string Serialize(GameState state);
    public static GameState Deserialize(string json);
    public const int SchemaVersion = 1;
}
```

Guarantees: `Deserialize(Serialize(s)) == s` for every reachable state (AC-2), including mid-match
states with hits, sunk ships and a half-consumed AI queue. The payload is described by
[state-schema.json](./state-schema.json). No filesystem or network access in this namespace.

## Error contract

| Situation | Outcome |
|---|---|
| Pending ship off the board or overlapping | `Move`/`Rotate` return the previous position with `PlacementError`; Confirm disabled (FR-003, FR-024) |
| `Begin` with every ship placed | `InvalidOperationException` (programming error, not a user path) |
| `ToLayout` on an incomplete or illegal draft | `InvalidOperationException`; the UI keeps Start disabled instead |
| Shot out of turn, repeated cell, after match end | `IntentRejected` event, state unchanged (FR-008, FR-010) |
| `StartMatch` with invalid layout | `ArgumentException` (programming error, not a user path) |
| Serialized payload with unknown `schemaVersion` | `NotSupportedException` (v2 will need a migration) |

## Deliberate omissions

No `Task`, `async`, `CancellationToken` or `IObservable` in the contract. Turn resolution and
placement validation are synchronous and side-effect free, which keeps determinism testable; timing
(the 0.5–1 s AI pause, FR-015) belongs to the ViewModel, not the engine.
