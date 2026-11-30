# Phase 1 Data Model: Battleship Mobile Game

Entities are plain C# types in `Battleship.Core` (no MAUI, no SQLite attributes). Persistence is two
SQLite tables created with additive `CREATE TABLE IF NOT EXISTS` in each repository's `Init` method,
following the existing `Data/*Repository` pattern.

## Coordinate

| Field | Type | Rules |
|---|---|---|
| `Row` | `int` | 0–9, displayed as 1–10 |
| `Column` | `int` | 0–9, displayed as A–J |

- `Label` returns the combined label (`"C7"` for column 2, row 6) — FR-001.
- Parsing accepts exactly one letter A–J (case-insensitive) plus a number 1–10; anything else is invalid
  and never reaches the engine from the UI.
- Equality is by value; coordinates are used as dictionary keys for shots.

## ShipKind

| Kind | Length |
|---|---|
| Carrier | 5 |
| Battleship | 4 |
| Cruiser | 3 |
| Submarine | 3 |
| Destroyer | 2 |

FR-002. Each fleet is exactly one of each.

## Ship

| Field | Type | Rules |
|---|---|---|
| `Kind` | `ShipKind` | one per fleet |
| `Orientation` | `Horizontal` \| `Vertical` | FR-003 |
| `Anchor` | `Coordinate` | top-left cell of the ship |
| `Cells` | `IReadOnlyList<Coordinate>` | derived: `Length` consecutive cells from the anchor |
| `Hits` | `ISet<Coordinate>` | subset of `Cells` |
| `IsSunk` | `bool` | `Hits.Count == Length` |
| `IsPlaced` | `bool` | anchor assigned and validated |

- A ship never overlaps another ship and never leaves the board (FR-004); ships may touch (Assumptions).
- `Hits` are recorded by `GameEngine`, never by the UI.

## Board

| Field | Type | Rules |
|---|---|---|
| `Side` | `BoardSide` (`Player` \| `Computer`) | one board per side per match |
| `Ships` | `IReadOnlyList<Ship>` | five ships |
| `Shots` | `IReadOnlyList<Shot>` | at most one per coordinate |
| `Size` | `10` | constant |

- Cell display state is **derived**, never stored: a cell is `Sunk` if it belongs to a sunk ship, `Hit`
  if it holds a hit shot, `Miss` if it holds a miss, otherwise `Ship` (own board only) or `Concealed`
  (enemy board) — FR-001.
- `TryGetShipAt(coordinate)` supports sunk detection.
- `HasUnresolvedHit` (a hit on a ship that is not sunk) drives the Hard opponent.

## Shot

| Field | Type | Rules |
|---|---|---|
| `Target` | `Coordinate` | untargeted cell at the time of firing |
| `By` | `Player` \| `Computer` | firing side |
| `Outcome` | `Miss` \| `Hit` \| `Sunk` | final result, never revised (FR-007) |
| `Order` | `int` | monotonic within the match |

- A rejected shot (already targeted, not that side's turn) produces no `Shot` row and no state change
  (FR-020).

## MatchState

| Field | Type | Rules |
|---|---|---|
| `SchemaVersion` | `int` | `1` for this release |
| `Difficulty` | `Normal` \| `Hard` | fixed for the match (FR-013) |
| `Phase` | `Placement` \| `PlayerTurn` \| `ComputerTurn` \| `Finished` | see lifecycle |
| `TurnCount` | `int` | completed player shots, shown as `Turn N` |
| `PlayerBoard` | `Board` | own fleet, always visible |
| `ComputerBoard` | `Board` | fleet concealed until hit (FR-001) |
| `Winner` | `Player` \| `Computer` \| `null` | set only in `Finished` |
| `StartedUtc` / `FinishedUtc` | `DateTimeOffset?` | UTC, for the record |

## MatchRecord

| Field | Type | Rules |
|---|---|---|
| `Outcome` | `Win` \| `Loss` | only completed matches (FR-017 excludes abandoned) |
| `Difficulty` | `Normal` \| `Hard` | recorded per match (FR-018) |
| `PlayerShots` | `int` | player shots fired in the match |
| `CompletedUtc` | `DateTimeOffset` | UTC |

The C# type is the four-field record in [contracts/game-engine.md](./contracts/game-engine.md):
`MatchRecord(Outcome Outcome, Difficulty Difficulty, int PlayerShots, DateTimeOffset CompletedUtc)`.
The table's autoincrement `ID` below is a storage key only and is not part of the type — nothing in the
app addresses a record by id.

`StatsCalculator` derives from the list: played, wins, losses, win rate (`wins / played`, `0` when
played is 0), average player shots per win (`—` when there are no wins), fewest shots in a win (`—`
when none).

## SQLite schema

Created in `Data/MatchRepository.cs` and `Data/MatchRecordRepository.cs`; all values are bound as
`@name` parameters (Principle III). Table names live in those `Init` methods, matching the existing
repositories.

```sql
CREATE TABLE IF NOT EXISTS SavedMatch (
    ID INTEGER PRIMARY KEY CHECK (ID = 1),
    SchemaVersion INTEGER NOT NULL,
    StateJson TEXT NOT NULL,
    UpdatedUtc TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS MatchRecord (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    Outcome INTEGER NOT NULL,      -- 0 = win, 1 = loss
    Difficulty INTEGER NOT NULL,   -- 0 = Normal, 1 = Hard
    PlayerShots INTEGER NOT NULL,
    CompletedUtc TEXT NOT NULL
);
```

- `CHECK (ID = 1)` enforces "one resumable match" in the schema rather than in code.
- `SavedMatch.SchemaVersion` is compared with `MatchState.SchemaVersion` on load; a mismatch discards
  the row, shows "this saved game cannot be resumed", and starts clean (Edge Cases).
- No `Board`/`Ship`/`Shot` tables: the snapshot carries them, so cell state is never stored twice.
- Schema changes stay additive (`IF NOT EXISTS`, guarded `ALTER TABLE`) per Principle IV.

## Snapshot JSON (v1)

Produced by `System.Text.Json` source generation registered in `Data/JsonContext.cs`.

```json
{
  "schemaVersion": 1,
  "difficulty": "Hard",
  "phase": "PlayerTurn",
  "turnCount": 7,
  "startedUtc": "2026-11-25T10:12:03Z",
  "winner": null,
  "playerBoard": {
    "ships": [
      { "kind": "Cruiser", "orientation": "Horizontal", "anchor": { "row": 2, "column": 4 },
        "hits": [ { "row": 2, "column": 4 }, { "row": 2, "column": 5 } ] }
    ],
    "shots": [ { "target": { "row": 3, "column": 1 }, "by": "Computer", "outcome": "Miss", "order": 1 } ]
  },
  "computerBoard": { "ships": [], "shots": [] }
}
```

- Board cells, sunk flags and unresolved hits are recomputed on load; only ships (with their hits) and
  shots are serialised.
- Unknown enum values fail deserialisation into a version mismatch rather than a resumed half-state.

## Validation rules (from requirements)

1. Fleet placement requires a valid in-bounds, non-overlapping layout for all five ships before
   `Phase` leaves `Placement` (FR-004, FR-006).
2. `FireAt` is rejected unless the target is inside the board, untargeted, and the phase is that side's
   turn; the rejection names the reason and changes nothing (FR-020).
3. The final cell of a ship sets `Outcome = Sunk`, marks the whole ship and announces its name (FR-010).
4. `Phase` becomes `Finished` the moment every ship on one board is sunk; no further shot is accepted
   and `Winner` is set (FR-011).
5. The player always fires first and one shot never grants another (FR-009).
6. Difficulty cannot change while a match is not `Finished` (Clarifications 2026-11-22).
7. Abandon requires an explicit confirmation, deletes the `SavedMatch` row and writes no
   `MatchRecord` (FR-017).

## Lifecycle

```text
Placement ──confirm──▶ PlayerTurn ──shot resolved──▶ ComputerTurn ──reply resolved──▶ PlayerTurn
     │                     │                             │
     │ abandon             │ enemy fleet sunk            │ player fleet sunk
     ▼                     ▼                             ▼
   (no match)          Finished                      Finished
```

- `Finished` → `Placement` on rematch (new `MatchState`, same difficulty preselected), or → home screen
  with no saved match.
- Resume restores the saved `Phase`; if the saved phase is `ComputerTurn`, the pending reply is resolved
  before the player may fire again (Edge Cases).
