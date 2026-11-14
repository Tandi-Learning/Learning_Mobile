# Phase 1 Data Model: Battleship – Single Player vs. AI

**Feature**: `001-battleship-game` | **Date**: 2026-11-12 | **Spec**: [spec.md](./spec.md) |
**Research**: [research.md](./research.md)

All types live in `Battleship.Engine` and are immutable records: a turn produces a new state plus a
list of events, never a mutation (Principle II, AC-1). Property names below are the C# names; the
serialized shape is in [contracts/state-schema.json](./contracts/state-schema.json).

## Entity: `Coordinate`

| Field | Type | Rules |
|---|---|---|
| `Column` | `int` 0–9 | Maps to board letters A–J (FR-001) |
| `Row` | `int` 1–10 | Numbered rows (FR-001) |

Derived: `ToNotation()` → `"C7"`, `TryParse(string, out Coordinate)` for a single entry point used by
tests and accessibility labels. Value equality by both fields; `GetHashCode` consistent.

## Entity: `Ship`

| Field | Type | Rules |
|---|---|---|
| `Type` | `ShipType` enum | Carrier 5, Battleship 4, Cruiser 3, Submarine 3, Destroyer 2 (FR-002) |
| `Origin` | `Coordinate` | Top-left cell of the ship in its orientation |
| `Orientation` | `Horizontal` \| `Vertical` | FR-003 |
| `Hits` | `IReadOnlySet<Coordinate>` | Cells hit so far; never contains a cell outside `Cells` |

Derived: `Length` (from `Type`), `Cells` (origin expanded along orientation), `IsSunk` =
`Hits.Count == Length` (FR-004). A hit on a sunk ship is impossible: sunk ships' cells are already
in `Hits`, and each cell can be fired at once (FR-006).

**Operations** — the model is immutable, and nothing assigns `Hits` after construction:

- `new Ship(type, origin, orientation)` — a new, unhit ship.
- `Hit(Coordinate cell)` — returns a new `Ship` with the cell recorded. Throws `ArgumentException`
  when the cell is not part of this ship, so `Hits` can never hold a foreign cell and can never grow
  past `Length`. Re-hitting a known cell returns an equal ship.
- `Ship.Restore(type, origin, orientation, hits)` — reconstitutes a ship from serialized state; used
  only by `GameStateSerializer` (AC-2).

There is deliberately no init-side validation that throws on assignment: with `Hit` as the only way
to add a hit, illegal states are unrepresentable instead of detected after construction.

## Entity: `Board`

| Field | Type | Rules |
|---|---|---|
| `Owner` | `Player` \| `Ai` | Exactly two boards per match |
| `Ships` | `IReadOnlyList<Ship>` | Exactly 5, one of each type (FR-002) |
| `FiredAt` | `IReadOnlySet<Coordinate>` | Cells the opponent has fired at; each cell at most once (FR-006) |

Derived: `AllSunk` = every ship `IsSunk` (FR-005); `RemainingShips` for the roster display (FR-018);
`WasFiredAt(Coordinate)` = membership in `FiredAt`. Public view for the opponent exposes **only**
fired cells (FR-017) — the engine never hands the AI a board containing un-hit ship positions.

**Representation note (resolves a prior inconsistency).** A board stores *occupancy*, not history:
`FiredAt` is a set of coordinates. Everything about a shot — who fired, its sequence number and its
outcome — lives once, in `GameState.Shots`. The serialized form follows the same rule:
`board.incomingShots` is a list of coordinates, while the outcomes are in the top-level `shots`
array. Nothing is lost, so the AC-2 round-trip claim holds. The alternative, storing `Shot` objects
on the board, would duplicate shot history in two places and let the copies disagree.

## Entity: `Shot`

| Field | Type | Rules |
|---|---|---|
| `Target` | `Coordinate` | Must not already appear in the target board's `FiredAt` (FR-006, FR-008) |
| `FiredBy` | `Player` \| `Ai` | Must match `Game.Turn` at the time of the shot (FR-007, FR-008) |
| `Outcome` | `Miss` \| `Hit` \| `HitAndSank(ShipType)` | Named ship only when the last section goes (FR-004, FR-009) |
| `Sequence` | `int` | 1-based, monotonically increasing; ordering is part of replayable state |

No timestamp: `DateTime` is forbidden in rule evaluation (Principle II).

## Entity: `FleetLayout`

Value object wrapping five placements: `ShipType → (Origin, Orientation)`. Validation, used both for
manual placement and for the AI's generated fleet:

1. Every required type present exactly once (FR-002).
2. All cells inside the 10x10 grid (FR-003, SC-003).
3. No two ships share a cell; adjacency is **legal** (FR-003, Assumptions).

Failure returns a structured reason (`OutOfBounds`, `Overlap`, `WrongFleetComposition`) so the UI can
state what is missing (FR-024).

## Entity: `FleetDraft` (placement in progress)

| Field | Type | Rules |
|---|---|---|
| `Placed` | `IReadOnlyList<Ship>` | 0–5 ships; partial drafts are legal, duplicating a `ShipType` is not |

A draft is the object the placement screen edits, and it is immutable: `Place`/`Move`/`Rotate`/`Remove`/`Randomize` (contract: `contracts/engine-api.md`, `IFleetPlacement`) each return a **new** draft plus an optional `PlacementError`. Only `ToLayout` converts a complete, legal draft into the `FleetLayout` that `StartMatch` accepts (FR-024). Consequences worth noting:

- An illegal intent returns the same draft with the reason, so the screen shows the rejection and the previous layout stays on screen (FR-003, SC-003).
- Because drafts are values, undo/redo needs no engine support — keep the previous draft.
- `Missing` on each result drives the "n ships remain" message (FR-024).

### `PendingPlacement` — the ship being positioned

| Field | Type | Rules |
|---|---|---|
| `Draft` | `FleetDraft` | The confirmed ships only; never contains the pending ship |
| `Ship` | `Ship` | The proposed position (origin + orientation); may be illegal |
| `Error` | `PlacementError?` | Set when the last `Move`/`Rotate` was refused; the ship stays at its last legal position |

One pending ship exists at a time, taken in fleet order by `Begin` (FR-022). `Confirm` copies it into the draft and clears it; `Cancel` discards it and the type becomes the next `Begin` again. Because the pending ship is a value and is not inside the draft, a rejected move cannot corrupt the confirmed layout, and `ToLayout` can never see a half-placed ship.

## Entity: `GameState` (the match)

| Field | Type | Rules |
|---|---|---|
| `Seed` | `int` | Chosen once at creation; drives AI choice and fleet generation (Principle II) |
| `Status` | `FleetPlacement` \| `InProgress` \| `Victory` \| `Defeat` \| `Abandoned` | Terminal states are final (FR-010) |
| `Turn` | `Player` \| `Ai` | Player starts (Assumptions); alternates after every resolved shot (FR-007) |
| `PlayerBoard`, `AiBoard` | `Board` | Both always present |
| `Shots` | `IReadOnlyList<Shot>` | Full ordered history (FR-009) |

### State transitions

```text
FleetPlacement --start(playerLayout)--> InProgress (Turn = Player)
InProgress --player shot resolves--> InProgress (Turn = Ai)   | Victory if AiBoard.AllSunk
InProgress --ai shot resolves-->     InProgress (Turn = Player) | Defeat  if PlayerBoard.AllSunk
InProgress --abandon--> Abandoned (no result recorded)          (FR-032)
Victory | Defeat --rematch--> FleetPlacement (fresh state)      (FR-025)
```

Illegal transitions are refused without consuming a turn: a shot while `Status != InProgress`, a shot
out of turn, a repeated cell, or any input during the AI's turn (FR-008, FR-020, SC-003).

## Entity: `SessionRecord`

| Field | Type | Rules |
|---|---|---|
| `Wins`, `Losses` | `int` | Incremented only on a completed match (FR-026) |

In memory for the app's lifetime; abandoned and unfinished matches never reach it (FR-032,
Assumptions). Not part of `GameState`, so it is absent from the serialized match payload.

## Entity: `IOpponent` / `AiOpponent`

`Coordinate ChooseShot(OpponentView view)` where `OpponentView` carries only: the board size, the
coordinates already fired at, and the outcomes of those shots. Realises AC-3: the engine's turn
routine is identical for the AI and for a future remote human.

## Relationship map

```text
GameState 1 ── 2 Board
Board     1 ── 5 Ship
Board     1 ── * Coordinate (FiredAt — occupancy only)
GameState 1 ── * Shot (history, ordered)
FleetLayout   ── 5 (ShipType, Origin, Orientation)
SessionRecord — separate, app-level, never serialized with the match
```

## Requirement traceability

| Requirement | Realised by |
|---|---|
| FR-001 | `Coordinate` column/row mapping and notation |
| FR-002 | `ShipType` lengths; `FleetLayout` composition check |
| FR-003 | `FleetLayout` bounds and overlap checks |
| FR-004, FR-005 | `Ship.IsSunk`, `Board.AllSunk`, terminal transition |
| FR-006, FR-008 | `FiredAt` uniqueness; turn and status guards |
| FR-007 | `Turn` alternation, no extra turn on a hit |
| FR-009 | `Shot.Outcome` + ordered `Shots` |
| FR-010, FR-025, FR-032 | `Status` transitions and rematch reset |
| FR-011, FR-012, FR-013 | `AiOpponent` with `OpponentView` and the fired-cell set |
| FR-014 | No difficulty concept in the model |
| FR-017 | `OpponentView` exposes fired cells only |
| FR-018, FR-021 | `RemainingShips`, terminal `Status` |
| FR-022, FR-023, FR-024 | `FleetLayout` validation results and reason codes |
| FR-026 | `SessionRecord` |
| FR-027 | State lives outside the view and survives re-binding |
| FR-030 | `OpponentView` is transport-agnostic; nothing depends on in-process fleet visibility |
| FR-031 | No network or account types anywhere in the model |
| FR-033 | Cell state modelled as a symbol + colour pair in the view layer |
