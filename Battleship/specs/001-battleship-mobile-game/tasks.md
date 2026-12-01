---

description: "Task list for the Battleship mobile game"
---

# Tasks: Battleship Mobile Game

**Input**: Design documents from `/specs/001-battleship-mobile-game/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md), [data-model.md](./data-model.md), [contracts/game-engine.md](./contracts/game-engine.md), [quickstart.md](./quickstart.md)

**Tests**: Included. The spec does not request TDD, but `.specify/memory/constitution.md` makes
testability non-negotiable (Principle II) and carries a `TODO(TEST_PROJECT)` marker, and
[quickstart.md](./quickstart.md) names the six test classes. Test tasks therefore appear first in each
story phase and must fail before the implementation task that follows.

**Organization**: Tasks are grouped by user story so each story is an independently testable increment.

## Format: `[ID] [P?] [Story] Description`

- **[P]**: Can run in parallel (different files, no dependency on an incomplete task)
- **[Story]**: Which user story this task belongs to (US1–US4)
- Every task names the exact file it touches

## Path Conventions

Repo root is the project root (`Battleship/`). The MAUI app keeps its existing root folders (`Models`,
`Data`, `PageModels`, `Pages`, `Services`, `Resources`); rules live in a sibling `Battleship.Core/`;
tests live in `tests/Battleship.Tests/`.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Add the two new projects and stop the MAUI project from globbing their sources.

- [x] T001 Create `Battleship.Core/Battleship.Core.csproj` targeting `net10.0` with `Nullable` and `ImplicitUsings` enabled, and add it to `Battleship.slnx`
- [x] T002 [P] Create `tests/Battleship.Tests/Battleship.Tests.csproj` targeting `net10.0` with `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk` and a `ProjectReference` to `Battleship.Core/Battleship.Core.csproj`, and add it to `Battleship.slnx`
- [x] T003 Remove `Battleship.Core/**` and `tests/**` from the MAUI project's default `Compile`, `None` and `MauiXaml` items in `Battleship.csproj`, and add `<ProjectReference Include="Battleship.Core/Battleship.Core.csproj" />` (without the removals both folders compile into the app a second time)
- [x] T004 [P] Add board cell colours as light/dark pairs — concealed, own ship, miss, hit, sunk — to `Resources/Styles/Colors.xaml` as `BoardCell*Light`/`BoardCell*Dark` colours for use in `AppThemeBinding` (the XAML compiler rejects `AppThemeBinding` and `OnAppTheme` as dictionary values)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: The domain model, persistence, services and the shared board control that every story uses.

**⚠️ CRITICAL**: No user story work can begin until this phase is complete.

### Domain (`Battleship.Core`, no MAUI, no SQLite types)

- [x] T005 [P] Implement `Coordinate` in `Battleship.Core/Game/Coordinate.cs` — `Row` and `Column` in `0–9` (displayed `1–10` and `A–J`), `Label` returns the combined label (`"C7"` for column 2, row 6), parsing accepts exactly one letter `A–J` (case-insensitive) plus a number `1–10`, equality by value so coordinates work as shot keys
- [x] T006 [P] Implement `ShipKind` with lengths `Carrier 5, Battleship 4, Cruiser 3, Submarine 3, Destroyer 2` in `Battleship.Core/Game/ShipKind.cs` and `Orientation` (`Horizontal`, `Vertical`) in `Battleship.Core/Game/Orientation.cs`
- [x] T007 [P] Implement `Difficulty` (`Normal`, `Hard`) in `Battleship.Core/Game/Difficulty.cs`, `MatchPhase` (`Placement`, `PlayerTurn`, `ComputerTurn`, `Finished`) in `Battleship.Core/Game/MatchPhase.cs`, `ShotOutcome` (`Miss`, `Hit`, `Sunk`) in `Battleship.Core/Game/ShotOutcome.cs`, and `BoardSide` (`Player`, `Computer`) in `Battleship.Core/Game/BoardSide.cs`
- [ ] T008 Implement `Ship` in `Battleship.Core/Game/Ship.cs` — `Kind`, `Orientation`, `Anchor` (top-left cell), `Cells` derived as `Length` consecutive cells from the anchor, `Hits` as a subset of `Cells`, `IsSunk` when `Hits.Count == Length`, `IsPlaced` when the anchor is assigned and validated
- [ ] T009 [P] Implement `Shot` in `Battleship.Core/Game/Shot.cs` — `Target`, `By` (`BoardSide`), `Outcome` (final, never revised), `Order` (monotonic within the match)
- [ ] T010 Implement `Board` in `Battleship.Core/Game/Board.cs` — `Side` (`BoardSide`), five `Ships`, `Shots` (at most one per coordinate), `Size` fixed at `10`; derive cell state and never store it: `Sunk` if the cell belongs to a sunk ship, `Hit` if it holds a hit shot, `Miss` if it holds a miss, otherwise `Ship` (own board) or `Concealed` (enemy board); expose `TryGetShipAt` and `HasUnresolvedHit`
- [ ] T011 Implement `MatchState` in `Battleship.Core/Game/MatchState.cs` — `SchemaVersion` = `1`, `Difficulty`, `Phase`, `TurnCount` (completed player shots), `PlayerBoard`, `ComputerBoard`, `Winner` (`BoardSide?`, `null` unless `Finished`), `StartedUtc`, `FinishedUtc`
- [ ] T012 Implement `FleetPlacer` in `Battleship.Core/Game/FleetPlacer.cs` per [contracts/game-engine.md](./contracts/game-engine.md#battleshipcoregamefleetplacer) — `TryPlace` returning `PlacementResult` with a `PlacementRejection` reason (`OutOfBounds`, `OverlapsShip`, `AlreadyPlaced`) and no board change on refusal (FR-004); `TryRotate` flipping a placed ship around its anchor (`NotPlaced`, `OutOfBounds`, `OverlapsShip`); `Remove`; `TryRandomLayout` placing exactly the kinds passed and leaving other ships untouched (FR-005); `IsComplete` as the five-ship gate (ships may touch)
- [ ] T013 Implement `GameEngine` in `Battleship.Core/Game/GameEngine.cs` per [contracts/game-engine.md](./contracts/game-engine.md) — `CanPlace` (in bounds, no occupied cell, no state change), `CreateMatch(difficulty, playerBoard, computerBoard)` throwing `ArgumentException` when either board is incomplete per `FleetPlacer.IsComplete`, and returning `Phase = PlayerTurn`, `TurnCount = 0`, empty shot lists, `FireAt` (reject an off-board target, an already-targeted cell, or a side not to move; otherwise append exactly one `Shot`, return `Miss`/`Hit`/`Sunk`, mark the whole ship on `Sunk`, set `Phase = Finished` and `Winner` when a fleet's last ship sinks, else pass the turn; never revise an earlier outcome)
- [ ] T014 [P] Implement `ITargetSelector` (`Coordinate ChooseTarget(Board enemyBoard, Random random)`) in `Battleship.Core/Ai/ITargetSelector.cs` and `NormalTargetSelector` in `Battleship.Core/Ai/NormalTargetSelector.cs` — uniform choice over untargeted cells, ignoring the layout, previous hits and adjacency
- [ ] T015 [P] Implement `MatchRecord(Outcome Outcome, Difficulty Difficulty, int PlayerShots, DateTimeOffset CompletedUtc)` in `Battleship.Core/Stats/MatchRecord.cs`, `Outcome` (`Win`, `Loss`) in `Battleship.Core/Stats/Outcome.cs`, `MatchStatistics` in `Battleship.Core/Stats/MatchStatistics.cs`, and `StatsCalculator.Summarize` returning it from `Battleship.Core/Stats/StatsCalculator.cs` — played, wins, losses, win rate (`wins / played`, `0` when played is `0`), average player shots per win and fewest shots in a win, each `null` when undefined so it renders `—`, never a divide-by-zero

### Persistence and services

- [ ] T016 [P] Add `SavedMatch` (`int SchemaVersion`, `string StateJson`, `DateTimeOffset UpdatedUtc`) in `Data/SavedMatch.cs` and register the persisted types (`MatchState`, `Board`, `Ship`, `Shot`, `Coordinate`, enums) for `System.Text.Json` source generation in `Data/JsonContext.cs`, with board cells, sunk flags and unresolved hits derived on load rather than serialised
- [ ] T017 [P] Implement `IMatchStore` in `Data/IMatchStore.cs` and `MatchRepository` implementing it in `Data/MatchRepository.cs` — `CREATE TABLE IF NOT EXISTS SavedMatch (ID INTEGER PRIMARY KEY CHECK (ID = 1), SchemaVersion INTEGER NOT NULL, StateJson TEXT NOT NULL, UpdatedUtc TEXT NOT NULL)`, bind every value as an `@name` parameter, upsert keeps exactly one row, `GetAsync` returns `null` when nothing is saved **and** when the stored `SchemaVersion` is unknown
- [ ] T018 [P] Implement `MatchRecordRepository` in `Data/MatchRecordRepository.cs` — `CREATE TABLE IF NOT EXISTS MatchRecord (ID INTEGER PRIMARY KEY AUTOINCREMENT, Outcome INTEGER NOT NULL, Difficulty INTEGER NOT NULL, PlayerShots INTEGER NOT NULL, CompletedUtc TEXT NOT NULL)`, `AppendAsync` and `ListAsync` ordered by `CompletedUtc`, append-only (nothing updates or deletes a record)
- [ ] T019 [P] Implement `IFeedbackService` in `Services/Feedback/IFeedbackService.cs`, `FeedbackService` in `Services/Feedback/FeedbackService.cs` and the platform part in `Services/Feedback/FeedbackService.Platform.cs` — `PlayHit()`, `PlayMiss()`, `PlaySunk()` plus `SoundEnabled`/`HapticsEnabled` backed by the `Preferences` keys `sound_enabled`/`haptics_enabled` (default `true`); each call applies the sound and the haptic independently and never throws when the platform lacks either
- [ ] T020 Implement `MatchService` in `Services/MatchService.cs` per [contracts/game-engine.md](./contracts/game-engine.md) — `ResumeAsync`, `StartAsync`, `FireAsync`, `FireComputerAsync`, `SaveAsync`, `AbandonAsync`, `RecordAsync`; `StartAsync` creates the computer's board and fills all five `ShipKind` values with `FleetPlacer.TryRandomLayout` using the seeded `Random` the service was given, then calls `GameEngine.CreateMatch`; persist after every resolved turn; `StartAsync` refuses to replace an unfinished match; surface every persistence failure through `IErrorHandler`

### Presentation foundation

- [ ] T021 [P] Implement `BoardCellViewModel` in `Models/BoardCellViewModel.cs` — `Coordinate`, `DisplayText`, `AccessibilityName` (`"C7, miss"`), `IsEnabled` (false once targeted or while the computer is thinking), `IsConcealed`, `Result`; one instance per cell
- [ ] T022 [P] Implement the reusable `BoardView` `ContentView` in `Pages/Controls/BoardView.xaml` and `Pages/Controls/BoardView.xaml.cs` — square `AspectRatio 1` `Grid` whose 10 rows and 10 columns are `*`, labels `A–J` above and `1–10` beside, 100 `Button` cells from one template, `AutomationProperties.Name` bound to `AccessibilityName`
- [ ] T023 Implement `ServiceRegistration.AddGameScreens` in `Services/ServiceRegistration.cs` and call it from `MauiProgram.cs` — register both repositories, `MatchService` (with its seeded `Random`) and the feedback service; each page model is registered here as it is created (T027, T029, T031, T053), and the shell routes belong to T034

**Checkpoint**: `dotnet build Battleship.Core/Battleship.Core.csproj` and `dotnet build Battleship.csproj -f net10.0-windows10.0.19041.0` both succeed before any story work starts.

---

## Phase 3: User Story 1 - Play a complete game against the computer (Priority: P1) 🎯 MVP

**Goal**: Place a fleet, trade exactly one shot per turn against the computer, see hit/miss/sunk immediately, and end with a winner plus rematch and menu actions.

**Independent Test**: Launch the app, accept a random layout, and play alternating shots until one fleet is destroyed; confirm hit/miss marking, sunk announcements, turn alternation, and the winner screen.

### Tests for User Story 1

> Write these first and confirm they fail before T027 onward.

- [ ] T024 [P] [US1] Write `tests/Battleship.Tests/FleetPlacerTests.cs` per [contracts/game-engine.md](./contracts/game-engine.md#battleshipcoregamefleetplacer) — lengths 5/4/3/3/2, horizontal and vertical placement, overlap and edge refusal with the reason reported, rotation refused when it would leave the board or overlap (anchor unchanged), a refused move leaving the previous placement intact, random layout valid and re-randomizable while keeping manually placed ships, `IsComplete` false until all five are placed (FR-002–FR-006)
- [ ] T025 [P] [US1] Write `tests/Battleship.Tests/GameEngineTests.cs` — one shot per cell, miss/hit/sunk outcomes, sunk names the ship and marks its whole length, fleet loss ends the match exactly once, a hit grants no extra shot, the player fires first, `CreateMatch` throws `ArgumentException` for an incomplete board, rejections change nothing, and concealment holds — an un-hit enemy ship cell reads `Concealed`, the same cell on the player's board reads `Ship`, and the enemy board shows only shot results (FR-001, FR-007–FR-011, FR-020)
- [ ] T026 [P] [US1] Write `tests/Battleship.Tests/NormalTargetSelectorTests.cs` — every untargeted cell reachable, never re-targets, ignores hit adjacency (FR-014, Normal half)

### Implementation for User Story 1

- [ ] T027 [US1] Implement `PageModels/HomePageModel.cs` — start a new match (Normal preselected at this stage), expose the sound and haptics toggles, no resume offer yet
- [ ] T028 [US1] Implement `Pages/HomePage.xaml` and `Pages/HomePage.xaml.cs` using `HomePageModel`
- [ ] T029 [US1] Implement `PageModels/PlacementPageModel.cs` per the contract's placement section — ship list with remaining lengths, select ship then cell, rotate before the tap, random layout for unplaced kinds, re-randomize, `StatusMessage` from every `PlacementRejection`, `CanConfirm` bound to `FleetPlacer.IsComplete`, progress preserved across rotation (FR-002–FR-006)
- [ ] T030 [US1] Implement `Pages/PlacementPage.xaml` and `Pages/PlacementPage.xaml.cs` using `BoardView` and `PlacementPageModel`
- [ ] T031 [US1] Implement `PageModels/BattlePageModel.cs` — `PlayerBoard`/`EnemyBoard` cell collections, `StatusMessage`, `IsComputerThinking`, `FireCommand`; resolve the player shot, then await a fixed ≈600 ms delay before the computer's reply, rejecting a second shot while a turn resolves (FR-007–FR-009, FR-020, FR-025)
- [ ] T032 [US1] Implement `Pages/BattlePage.xaml` and `Pages/BattlePage.xaml.cs` — both boards via `BoardView`, difficulty and `Turn N` (completed player shots), one live feedback line, "Computer is thinking" shown only during the computer's turn, boards and scrolling staying responsive
- [ ] T033 [US1] Add the finished state to `BattlePageModel` and `Pages/BattlePage.xaml` — winner named on the last sunk ship, no further shot accepted, rematch with the previous difficulty preselected and changeable before the first shot, or return to home, previous marks and state fully cleared (FR-011, FR-012)
- [ ] T034 [US1] Update `AppShell.xaml` and `AppShell.xaml.cs` — flyout holds Home and Record, keep the theme footer, register the `placement` and `battle` routes (the single place routes are registered) (FR-006 keeps battle unreachable until the fleet is confirmed)
- [ ] T035 [US1] Ensure results are never colour-only — bind a glyph **and** a word (hit, miss, sunk, concealed) in the `Pages/Controls/BoardView.xaml` cell template and in `Models/BoardCellViewModel.cs` `DisplayText` (FR-022)
- [ ] T036 [US1] Verify: `dotnet test tests/Battleship.Tests/Battleship.Tests.csproj` passes, then complete quickstart manual run 1 choosing Normal — a first shot reachable in under 60 s without reading instructions (SC-001)

**Checkpoint**: User Story 1 is playable end to end on Normal with no saved match and no record screen.

---

## Phase 4: User Story 2 - Choose a difficulty that matches skill (Priority: P2)

**Goal**: Exactly two difficulties before the first shot; Normal fires without strategy, Hard hunts adjacent to unresolved hits and searches on a spread-out pattern.

**Independent Test**: Start one game on each difficulty with the same fleet layout and compare targeting — random on Normal, adjacent follow-up after a hit on Hard.

### Tests for User Story 2

- [ ] T037 [P] [US2] Write `tests/Battleship.Tests/HardTargetSelectorTests.cs` — adjacency after a hit, extension of an existing collinear line, parity search when no unresolved hit remains, isolated cells skipped, and an average of ≤65 shots over 20 seeded layouts, each played to a fleet loss (FR-014, SC-007)

### Implementation for User Story 2

- [ ] T038 [US2] Implement `HardTargetSelector` in `Battleship.Core/Ai/HardTargetSelector.cs` — target neighbours of the most recent unresolved hit, prefer extending a run of two or more collinear hits, prefer cells where a straight run of the remaining length still fits; otherwise pick untargeted cells on `(row + column) % 2 == 0`, excluding cells no remaining ship could occupy
- [ ] T039 [US2] Add difficulty selection to `Pages/HomePage.xaml` and `PageModels/HomePageModel.cs` — exactly `Normal` and `Hard`, chosen before the first shot, stored in `MatchState.Difficulty` (FR-013)
- [ ] T040 [US2] Map `Difficulty` to `ITargetSelector` where the match is created (`Services/MatchService.cs` / `Services/ServiceRegistration.cs`) and refuse any mid-match difficulty change (Clarifications 2026-11-22)
- [ ] T041 [US2] Show the current difficulty on the battle screen in `Pages/BattlePage.xaml`, and preselect the same difficulty on rematch while allowing it to be changed there (FR-012, FR-013, US2 scenario 4)
- [ ] T042 [US2] Verify: `tests/Battleship.Tests/HardTargetSelectorTests.cs` passes including the ≤65-shot simulation, then complete quickstart manual runs 4 and 13 from [quickstart.md](./quickstart.md)

**Checkpoint**: Both difficulties are playable and independently testable; Normal behaviour is unchanged.

---

## Phase 5: User Story 3 - Leave and resume an unfinished game (Priority: P3)

**Goal**: The exact match survives backgrounding, force-quit and rotation; abandoning it is deliberate and leaves no trace.

**Independent Test**: Start a game, fire two shots, force-quit, relaunch, choose resume, and confirm boards, marks, turn and difficulty match the moment of exit.

### Tests for User Story 3

- [ ] T043 [P] [US3] Write `tests/Battleship.Tests/MatchRepositoryTests.cs` against a temporary SQLite file — snapshot round-trip, `CHECK (ID = 1)` keeps a single row, an unknown `SchemaVersion` reports "nothing to resume", records stay append-only (FR-015, FR-017)

### Implementation for User Story 3

- [ ] T044 [US3] Persist after every resolved turn from `PageModels/BattlePageModel.cs` through `Services/MatchService.cs`, so a quit between the player's shot and the reply cannot lose either (FR-015)
- [ ] T045 [US3] Add the resume offer to `PageModels/HomePageModel.cs` and `Pages/HomePage.xaml` — restore the saved boards, marks, turn and difficulty exactly (FR-016, SC-005)
- [ ] T046 [US3] Handle a saved `ComputerTurn` phase on resume in `PageModels/BattlePageModel.cs` — resolve the pending reply before the player may fire again (Edge Cases)
- [ ] T047 [US3] Implement abandon in `PageModels/HomePageModel.cs` and `PageModels/BattlePageModel.cs` — explicit confirmation, delete the `SavedMatch` row, write no `MatchRecord`, leave no leftover state (FR-017)
- [ ] T048 [US3] Handle an incompatible saved shape in `Services/MatchService.cs` — show "this saved game cannot be resumed", discard the row and start clean (Edge Cases)
- [ ] T049 [US3] Clear the saved match when a match finishes and show no resume offer for it (`Services/MatchService.cs`, `PageModels/HomePageModel.cs`) (US3 scenario 4)
- [ ] T050 [US3] Verify: `tests/Battleship.Tests/MatchRepositoryTests.cs` passes, then run quickstart manual runs 5 and 6 from `specs/001-battleship-mobile-game/quickstart.md`

**Checkpoint**: Interruption at any point in the turn restores the identical game; abandon is irreversible and unrecorded.

---

## Phase 6: User Story 4 - See personal results over time (Priority: P4)

**Goal**: A device-local record of completed matches — played, wins, losses, win rate, average shots per win, fewest shots in a win.

**Independent Test**: Play and finish three matches with known outcomes, open the record screen, and confirm the counters and averages match.

### Tests for User Story 4

- [ ] T051 [P] [US4] Write `tests/Battleship.Tests/StatsCalculatorTests.cs` — empty input yields zeroed counts and `—` for undefined averages, win rate, average and fewest shots from wins only, abandoned matches absent (FR-018, US4)

### Implementation for User Story 4

- [ ] T052 [US4] Append a `MatchRecord` through `Services/MatchService.cs` when a match ends and never on abandon (FR-017, FR-018)
- [ ] T053 [US4] Implement `PageModels/RecordPageModel.cs` — the six values from `StatsCalculator`, zeros plus a short encouragement when nothing is recorded, no error state on empty (US4 scenario 1)
- [ ] T054 [US4] Implement `Pages/RecordPage.xaml` and `Pages/RecordPage.xaml.cs` using `RecordPageModel`, reachable from the shell flyout
- [ ] T055 [US4] Verify: `tests/Battleship.Tests/StatsCalculatorTests.cs` passes, then run quickstart manual run 12 from `specs/001-battleship-mobile-game/quickstart.md` (empty record, then one win and one loss)

**Checkpoint**: All four stories work independently; the record survives an app restart.

---

## Phase 7: Polish & Cross-Cutting Concerns

**Purpose**: The success criteria that no unit test reaches.

- [ ] T056 [P] Layout pass in `Pages/BattlePage.xaml`, `Pages/PlacementPage.xaml` and `Resources/Styles/Styles.xaml` — `AspectRatio 1` star grids, two boards side by side in landscape, no clipping at the largest system font size (FR-024, SC-006)
- [ ] T057 [P] Screen-reader pass over `Pages/HomePage.xaml`, `Pages/PlacementPage.xaml`, `Pages/BattlePage.xaml` and `Pages/RecordPage.xaml` — coordinate plus state on every cell, results announced through `SemanticScreenReader`, focus order usable (FR-021, SC-004)
- [ ] T058 Confirm the sample project-management screens and page models stay on disk but unregistered from `AppShell.xaml`, and that the app opens on Home (Complexity Tracking follow-up, not a deletion)
- [ ] T059 Complete quickstart manual runs 2, 3, 7–11 and 14 from [quickstart.md](./quickstart.md) (duplicate taps, sinking, concealment, rotation, settings persistence, airplane mode, 100-shot timing) and record pass/fail in `specs/001-battleship-mobile-game/tasks.md`
- [ ] T060 Confirm `dotnet build Battleship.csproj -f net10.0-windows10.0.19041.0` produces zero new warnings and `dotnet test tests/Battleship.Tests/Battleship.Tests.csproj` is green (the plan does not enable `TreatWarningsAsErrors`; new code must still be clean)

---

## Dependencies & Execution Order

### Phase Dependencies

- **Setup (Phase 1)**: no dependencies — start immediately. T003 must precede any compilation of the MAUI project once Core exists.
- **Foundational (Phase 2)**: depends on Setup; **blocks all four stories**
- **User Stories (Phase 3–6)**: each depends only on Foundational; they may run in parallel or in priority order
- **Polish (Phase 7)**: depends on the stories it exercises

### User Story Dependencies

| Story | Depends on | Integrates with |
|---|---|---|
| US1 (P1) | Phase 2 | — (defines the loop the others extend) |
| US2 (P2) | Phase 2 | US1's home and battle screens (adds a selector and a choice) |
| US3 (P3) | Phase 2 | US1's battle loop (adds persistence calls) |
| US4 (P4) | Phase 2 | US1's match end (adds the record append) |

No story requires another to be finished: US2 needs only a difficulty source, US3 only a persistable
`MatchState`, US4 only completed records.

### Within Each Story

- Tests first and failing before implementation (T024–T026 before T027+; T037 before T038; T043 before T044; T051 before T052)
- Domain types before the services that orchestrate them (`Battleship.Core` → `MatchService` → page models)
- Page model before its XAML page
- Story complete and verified before moving to the next priority, unless working in parallel

### Parallel Opportunities

- T002 and T004 alongside T001/T003
- T005–T007, T009, T014–T019, T021, T022 are all independent files within Phase 2
- All US1 test files (T024, T025, T026) in parallel
- Once Phase 2 is done, US1–US4 can proceed in parallel across four workers
- T056 and T057 are independent polish passes

---

## Parallel Example: User Story 1

```bash
# All three test classes for the core loop, written together:
Task: "FleetPlacer tests in tests/Battleship.Tests/FleetPlacerTests.cs"
Task: "GameEngine tests in tests/Battleship.Tests/GameEngineTests.cs"
Task: "NormalTargetSelector tests in tests/Battleship.Tests/NormalTargetSelectorTests.cs"
```

## Parallel Example: Phase 2

```bash
# Independent Core files with no shared dependency:
Task: "Coordinate in Battleship.Core/Game/Coordinate.cs"
Task: "ShipKind and Orientation in Battleship.Core/Game/ShipKind.cs"
Task: "Difficulty, MatchPhase, ShotOutcome, BoardSide in Battleship.Core/Game/"
Task: "MatchRecord, Outcome, MatchStatistics and StatsCalculator in Battleship.Core/Stats/"
```

---

## Implementation Strategy

### MVP First (User Story 1 only)

1. Phase 1 — Setup (T001–T004)
2. Phase 2 — Foundational (T005–T023); nothing playable yet, but every seam exists
3. Phase 3 — US1 (T024–T036)
4. **STOP and validate**: a full match on Normal, start to winner. This is the shippable MVP.
5. Build succeeds with zero warnings and the three US1 test classes are green before continuing

### Incremental Delivery

1. Setup + Foundational → foundation ready
2. US1 → a complete game, playable and testable → MVP
3. US2 → two opponents instead of one
4. US3 → matches survive interruption
5. US4 → progress across sessions

Each step leaves the previous one working: US2 changes which selector is constructed, US3 adds
persistence calls to the same loop, US4 appends a row at the same end-of-match point.

### Task Counts

| Phase | Tasks | Count |
|---|---|---|
| 1 Setup | T001–T004 | 4 |
| 2 Foundational | T005–T023 | 19 |
| 3 US1 (P1) | T024–T036 | 13 |
| 4 US2 (P2) | T037–T042 | 6 |
| 5 US3 (P3) | T043–T050 | 8 |
| 6 US4 (P4) | T051–T055 | 5 |
| 7 Polish | T056–T060 | 5 |
| **Total** | | **60** |

Parallelizable: 22 tasks carry `[P]`.

---

## Notes

- `[P]` means different files and no dependency on an incomplete task
- Tests must fail before the implementation task that follows them
- Every SQL value is an `@name` parameter; no page model opens a `SqliteConnection`
- `Battleship.Core` must never reference a MAUI, Shell, `Preferences` or SQLite type
- Concealment (FR-001) is a requirement: an un-hit enemy ship cell must render as concealed everywhere, including in tests
- The plan does not enable `TreatWarningsAsErrors`; zero new warnings is still the bar
- Commit after each task or logical group; the repository currently tracks neither `.specify/` nor `specs/`
