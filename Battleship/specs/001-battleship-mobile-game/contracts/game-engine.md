# Phase 1 Contracts: Battleship Mobile Game

The feature exposes no network API. Its interfaces are the C# seams between layers; the constitution
and the tests depend on these signatures and invariants. `Battleship.Core` types carry no MAUI,
Shell, `Preferences` or SQLite dependency.

## `Battleship.Core.Game.GameEngine`

```csharp
public sealed class GameEngine
{
    public static MatchState CreateMatch(Difficulty difficulty, Board playerBoard, Board computerBoard);
    public static bool CanPlace(Board board, ShipKind kind, Coordinate anchor, Orientation orientation);
    public static ShotOutcome FireAt(MatchState match, BoardSide side, Coordinate target);
}
```

| Member | Contract |
|---|---|
| `CanPlace` | True only when every cell of the ship is on the board and no cell is occupied. Ships may touch. No state changes. |
| `CreateMatch` | Requires both boards complete (`FleetPlacer.IsComplete`); returns `Phase = PlayerTurn`, `TurnCount = 0`, empty shot lists. Throws `ArgumentException` for an incomplete or invalid fleet — the UI validates the player's own board before confirming, and `MatchService.StartAsync` fills the computer's. |
| `FireAt` | Throws/rejects for a target outside the board, an already-targeted cell, or a side that is not to move. Otherwise appends exactly one `Shot`, records the hit, returns `Miss`, `Hit` or `Sunk`, and — on `Sunk` — marks every cell of that ship. When the last ship of a fleet sinks it sets `Phase = Finished` and `Winner`; otherwise it moves `Phase` to the other side. Never revises an earlier outcome. |

Invariants: a `Shot` exists at most once per coordinate per board; `Winner` is a `BoardSide?` that is
`null` unless `Phase == Finished`, where it names the surviving side, and no further `FireAt` succeeds;
`TurnCount` equals the number of player shots.

## `Battleship.Core.Game.FleetPlacer`

```csharp
public enum PlacementRejection { None, OutOfBounds, OverlapsShip, AlreadyPlaced, NotPlaced }

public readonly record struct PlacementResult(bool Accepted, PlacementRejection Rejection);

public static class FleetPlacer
{
    public static PlacementResult TryPlace(Board board, ShipKind kind, Coordinate anchor, Orientation orientation);
    public static PlacementResult TryRotate(Board board, ShipKind kind);
    public static bool Remove(Board board, ShipKind kind);
    public static bool TryRandomLayout(Board board, IReadOnlyList<ShipKind> kinds, Random random);
    public static bool IsComplete(Board board);
}
```

| Member | Contract |
|---|---|
| `TryPlace` | `Accepted` only when `GameEngine.CanPlace` holds for that kind, anchor and orientation; adds the ship on success. On refusal the board is unchanged and the rejection names the cause — `OutOfBounds`, `OverlapsShip`, or `AlreadyPlaced` — so the screen can state why (FR-004). A placed kind is moved through `Remove`, never placed twice. |
| `TryRotate` | Flips a placed ship around its own anchor (FR-003). Refuses with `NotPlaced`, `OutOfBounds` or `OverlapsShip` and leaves the ship untouched. Never moves the anchor. |
| `Remove` | True when a placed ship of that kind was removed, false when it was not placed. Sets `IsPlaced` false; safe before the first shot only, since placement closes once `Phase` leaves `Placement`. |
| `TryRandomLayout` | Places exactly the kinds passed, leaving every other ship where it is, and returns true when the board ends complete and valid (FR-005). Ships may touch. Deterministic for a given `Random` state; on false nothing changes. |
| `IsComplete` | True only when exactly the five kinds are placed, each in bounds and non-overlapping. This is the gate behind confirm (FR-006). |

Invariants: a board never holds two ships of one kind or overlapping cells; every mutation above leaves
`Shots` untouched.

## `Battleship.PageModels.PlacementPageModel`

```csharp
public sealed class PlacementPageModel
{
    ShipKind? SelectedShip { get; }
    Orientation Orientation { get; }
    IReadOnlyList<ShipKind> RemainingShips { get; }
    string StatusMessage { get; }
    bool CanConfirm { get; }
    IAsyncRelayCommand RotateCommand { get; }
    IAsyncRelayCommand RandomLayoutCommand { get; }
    IAsyncRelayCommand ConfirmCommand { get; }
    void SelectShip(ShipKind kind);
    void PlaceAt(Coordinate anchor);
}
```

- **Rotation flips the pending direction before the tap.** `RotateCommand` toggles `Orientation` and changes
  no board state; the next `PlaceAt` uses the new direction. Selecting an already-placed ship reads that
  ship's current orientation, so `TryRotate` only matters when repositioning.
- `PlaceAt` moves a ship atomically: an already-placed kind is removed, then re-placed at the new anchor,
  and the previous placement is restored if the new one is refused. Tapping an occupied cell never
  silently discards a ship.
- Every refusal writes `StatusMessage` from the `PlacementRejection` reason (FR-004), and a successful
  placement clears it.
- `RemainingShips` lists every kind with `IsPlaced == false`, in fleet order, with its length read from
  `ShipKind` — the ship list FR-002 requires to stay visible during placement.
- `RandomLayoutCommand` passes the kinds the player has not placed by tap, so a second request re-rolls
  the auto-placed ships while keeping manual ones, and clears `SelectedShip` (FR-005).
- `CanConfirm` is `FleetPlacer.IsComplete` and the only route into battle (FR-006).
- The page model keeps only the manual-versus-auto distinction; the `Board` is the single source of truth,
  so placing, rotating and moving cannot drift from what `StartAsync` will validate.

## `Battleship.Core.Ai.ITargetSelector`

```csharp
public interface ITargetSelector
{
    Coordinate ChooseTarget(Board enemyBoard, Random random);
}
```

- Returns an untargeted cell on `enemyBoard`, always. Never throws for a board with untargeted cells;
  the caller stops before asking when the board is full.
- Reads only `enemyBoard` (ships and shots), never the player's board.
- Deterministic for a given `Random` state.

### `NormalTargetSelector`

- Considers every untargeted cell with equal probability.
- Ignores the ship layout, previous hits and adjacency (FR-014).

### `HardTargetSelector`

- If the board has unresolved hits (hit cells on ships not yet sunk), returns an adjacent untargeted
  cell of the most recent one, preferring to extend an existing line of two or more collinear hits, and
  preferring cells where a straight run of remaining length still fits.
- Otherwise returns an untargeted cell on a checkerboard parity (`(row + column) % 2 == 0`), excluding
  cells where no remaining ship could fit, so isolated cells are never probed (FR-014, SC-007).
- Never returns a cell that cannot contain any remaining ship while a valid candidate exists.

## `Battleship.Core.Stats`

```csharp
public sealed record MatchRecord(Outcome Outcome, Difficulty Difficulty, int PlayerShots, DateTimeOffset CompletedUtc);

public static class StatsCalculator
{
    public static MatchStatistics Summarize(IReadOnlyList<MatchRecord> records);
}
```

- Empty input yields zeroed counts and undefined averages represented as `null` (rendered "—"), never
  an exception or a divide-by-zero (US4 scenario 1).
- Win rate is `wins / played`; average and fewest shots consider wins only (FR-018).

## `Battleship.Services.MatchService`

```csharp
public sealed class MatchService
{
    public Task<MatchState?> ResumeAsync();
    public Task<MatchState> StartAsync(Difficulty difficulty);
    public Task<ShotOutcome> FireAsync(Coordinate target);
    public Task<ShotOutcome> FireComputerAsync();
    public Task SaveAsync();
    public Task AbandonAsync();
    public Task<IReadOnlyList<MatchRecord>> RecordAsync();
}
```

- `StartAsync` refuses to replace an existing unfinished match without a prior `AbandonAsync`
  (Assumptions: one match at a time). It creates the computer's board and places all five ship kinds
  on it with `FleetPlacer.TryRandomLayout`, using the `Random` the service was constructed with (tests
  pass a seeded instance), then hands both boards to `GameEngine.CreateMatch`.
- `FireAsync` persists after the shot resolves; `FireComputerAsync` does the same after the reply
  (FR-015), and appends the `MatchRecord` when the reply ends the match.
- `AbandonAsync` deletes the saved row and writes no record (FR-017).
- Every persistence failure surfaces through `IErrorHandler`; no method swallows an exception.

## `Battleship.Data.IMatchStore` (implemented by `MatchRepository`)

```csharp
Task<SavedMatch?> GetAsync();
Task UpsertAsync(SavedMatch match);
Task DeleteAsync();
```

- `SavedMatch` is `(int SchemaVersion, string StateJson, DateTimeOffset UpdatedUtc)` plus the row id 1.
- `UpsertAsync` keeps exactly one row (`INSERT ... ON CONFLICT(ID) DO UPDATE` guarded by `ID = 1`).
- `GetAsync` returns `null` when no match is saved and when the stored `SchemaVersion` is unknown; the
  caller treats both as "nothing to resume".

## `Battleship.Data.MatchRecordRepository`

```csharp
Task AppendAsync(MatchRecord record);
Task<IReadOnlyList<MatchRecord>> ListAsync();
```

- Append-only; nothing updates or deletes a record. Ordering by `CompletedUtc` is stable for the record
  screen.

## `Battleship.Services.Feedback.IFeedbackService`

```csharp
public interface IFeedbackService
{
    bool SoundEnabled { get; set; }
    bool HapticsEnabled { get; set; }
    void PlayHit();
    void PlayMiss();
    void PlaySunk();
}
```

- Flags read and write the `Preferences` keys `sound_enabled` / `haptics_enabled` (default `true`).
- Implementations must never throw when the platform has no sound or haptics; a disabled flag makes the
  call a no-op. Visual and screen-reader feedback is never conditional on this service (FR-023).

## Presentation contracts

- `BoardCellViewModel`: `Coordinate`, `DisplayText` (glyph or blank), `AccessibilityName`
  (`"C7, miss"`), `IsEnabled` (false once targeted or while the computer is thinking),
  `IsConcealed`, `Result` — one instance per cell, 100 per board.
- `BattlePageModel` exposes `PlayerBoard`, `EnemyBoard` cell collections, `StatusMessage`,
  `IsComputerThinking`, and `FireCommand`; it rejects a second shot while a turn is resolving
  (FR-020).
- Every page model obtains data only through `MatchService` and repositories; no SQL in page models
  (Principle I).
