# Tasks: Battleship – Single Player vs. AI

**Input**: Design documents from `specs/001-battleship-game/`

**Prerequisites**: [plan.md](./plan.md), [spec.md](./spec.md), [research.md](./research.md),
[data-model.md](./data-model.md), [contracts/engine-api.md](./contracts/engine-api.md),
[contracts/state-schema.json](./contracts/state-schema.json), [quickstart.md](./quickstart.md)

**Regenerated**: 2026-11-13, after FR-034 (launch home screen) and SC-008 (cell labels) were added.
Task IDs are unchanged from the previous generation, so completed work keeps its number.

**Tests**: Required, not optional. Constitution Principle IV mandates test-first for game rules and
Principle II makes determinism a test, so every story below starts with its failing tests.

**Organization**: Tasks are grouped by user story from `spec.md` so each story is independently
implementable, testable and shippable.

## Format: `[ID] [P?] [Story] Description`

- **[P]** = parallelizable: different files, no dependency on an incomplete task
- **[Story]** = US1..US4, mapped to the user stories in `spec.md`
- Every task names the exact file it touches

## Path Conventions

Four projects at repository root, per `plan.md`:

```text
src/Battleship.Engine/        # net10.0, no MAUI reference (Principle I)
src/Battleship.ViewModels/    # net10.0 + CommunityToolkit.Mvvm, testable headless (Principle IV)
src/Battleship.App/           # MAUI: XAML views, board controls, DI host
tests/Battleship.Engine.Tests/# net10.0, xUnit: all engine and ViewModel tests
```

`ViewModels` is a separate project and not a folder inside the app: the test project targets
`net10.0` and cannot reference a MAUI platform-TFM project, so this is the only way to keep
Principle IV's "ViewModel logic testable without a UI host" true.

---

## Phase 1: Setup (Shared Infrastructure)

**Purpose**: Scaffolding, so that nothing is written before a headless build and test loop exists.

- [x] T001 Create `Battleship.slnx` (SDK 10 default solution format) at repository root and the `src/` and `tests/` directory skeleton
- [x] T002 Create `src/Battleship.Engine/Battleship.Engine.csproj` targeting `net10.0` with `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`
- [x] T003 [P] Create `tests/Battleship.Engine.Tests/Battleship.Engine.Tests.csproj` targeting `net10.0` with xUnit + `Microsoft.NET.Test.Sdk`, referencing the engine and ViewModels projects
- [x] T004 [P] Create `src/Battleship.ViewModels/Battleship.ViewModels.csproj` targeting `net10.0` with `CommunityToolkit.Mvvm`, referencing the engine (Principle IV: ViewModels must be testable without a UI host)
- [x] T005 [P] Create `src/Battleship.App/Battleship.App.csproj` with MAUI and target frameworks `net10.0-android`, `net10.0-ios`, `net10.0-maccatalyst`, referencing engine and ViewModels
- [x] T006 Add all four projects to `Battleship.slnx` and pin package versions (CommunityToolkit.Mvvm, xUnit, Microsoft.NET.Test.Sdk, xunit.runner.visualstudio) in the `*.csproj` files under `src/` and `tests/`
- [x] T007 Configure `.editorconfig` and `Directory.Build.props` at the repository root: nullable + implicit usings + warnings-as-errors for authored code under `src/` and `tests/`, with XAML-generated code excluded per the constitution's review note
- [x] T008 Verify scaffolding: `dotnet build` succeeds for all projects and `dotnet test tests/Battleship.Engine.Tests/` runs headlessly with zero tests, no MAUI workload required (Principle I gate)

---

## Phase 2: Foundational (Blocking Prerequisites)

**Purpose**: Entities and the public engine surface every story depends on. No story work until this
phase is green.

**⚠️ CRITICAL**: Blocks all four user stories.

### Tests first

- [x] T009 Write the failing foundational tests in `tests/Battleship.Engine.Tests/ModelContractTests.cs`, `FleetValidationTests.cs` and `SerializationTests.cs`: ship lengths 5/4/3/3/2, `IsSunk` only when every cell is hit, board `AllSunk`, each `PlacementError` (OutOfBounds, Overlap, WrongFleetComposition), and `Deserialize(Serialize(s)) == s` (FR-001 to FR-006, AC-2). They must fail to compile until T010–T019 land — that is the red step

### Implementation

- [ ] T010 [P] Implement `Coordinate` in `src/Battleship.Engine/Model/Coordinate.cs`: `Column` 0–9 ↔ A–J, `Row` 1–10, notation format/parse, value equality (FR-001, SC-008)
- [ ] T011 [P] Implement `ShipType` in `src/Battleship.Engine/Model/ShipType.cs` with lengths Carrier 5, Battleship 4, Cruiser 3, Submarine 3, Destroyer 2 (FR-002)
- [ ] T012 [P] Implement `Ship` record in `src/Battleship.Engine/Model/Ship.cs`: `Type`, `Origin`, `Orientation`, `Hits` set, derived `Length`/`Cells`/`IsSunk == Hits.Count == Length`, plus `Hit(Coordinate)` and `Restore(...)` per `data-model.md` (FR-003, FR-004)
- [ ] T013 [P] Implement `Shot` record in `src/Battleship.Engine/Model/Shot.cs`: `Target`, `FiredBy`, `Outcome` (Miss | Hit | HitAndSank(ShipType)), 1-based `Sequence`, **no timestamp** (FR-009, Principle II)
- [ ] T014 [P] Implement `GameStatus` and `Turn` enums in `src/Battleship.Engine/Model/GameState.cs` (FR-007, FR-010)
- [ ] T015 Implement `Board` record in `src/Battleship.Engine/Model/Board.cs`: `Owner`, exactly 5 `Ships`, `FiredAt` as `IReadOnlySet<Coordinate>`, derived `AllSunk`/`RemainingShips`/`WasFiredAt`; the opponent-facing view exposes `FiredAt` only (FR-005, FR-006, FR-017, FR-018)
- [ ] T016 Implement `FleetLayout` + `FleetValidator` in `src/Battleship.Engine/Rules/FleetValidator.cs` returning `OutOfBounds` | `Overlap` | `WrongFleetComposition`; adjacency between ships is legal (FR-002, FR-003, FR-024)
- [ ] T017 [P] Implement `IRandomSource` + `SeededRandomSource` in `src/Battleship.Engine/Random/` wrapping `System.Random` from an explicit seed; no ambient generator anywhere (Principle II, research D2)
- [ ] T018 [P] Implement `GameEvent` variants and `TurnResult` in `src/Battleship.Engine/Turn/` exactly as specified in `contracts/engine-api.md` (ShotResolved, ShipSunk, TurnChanged, MatchEnded, IntentRejected)
- [ ] T019 Implement `ITurnEngine.StartMatch` in `src/Battleship.Engine/Turn/TurnEngine.cs`: validate the layout, generate the AI fleet from the seed, set `Status=InProgress`, `Turn=Player` (FR-011, FR-025)
- [ ] T020 Implement `GameStateSerializer` in `src/Battleship.Engine/Serialization/GameStateSerializer.cs` using `System.Text.Json` with `schemaVersion = 1`, matching `contracts/state-schema.json` (AC-2)
- [ ] T021 Run `dotnet test tests/Battleship.Engine.Tests/`: T009's tests must now pass; fix the implementation, never the assertion (Principle IV)

**Checkpoint**: engine builds headless, models and serialization green — stories can begin.

---

## Phase 3: User Story 1 – Play a complete match against the AI (Priority: P1) 🎯 MVP

**Goal**: Open the app, get a fleet, exchange shots with the AI, see who won.

**Independent Test**: Launch with the fleet pre-placed, fire until one side loses all five ships, and
confirm the win/loss result appears and further fire is refused.

### Tests first (must fail)

- [ ] T022 [P] [US1] Write `tests/Battleship.Engine.Tests/ShotResolutionTests.cs`: miss, hit, sunk only on the last section, last sunk ship ends the match on that shot, no shot after the end (FR-004, FR-005, FR-009, FR-010)
- [ ] T023 [P] [US1] Write `tests/Battleship.Engine.Tests/TurnOrderTests.cs`: player fires first, strict alternation, no extra turn on a hit, repeated cell refused, out-of-turn refused, each rejection consumes no turn (FR-006, FR-007, FR-008)
- [ ] T024 [P] [US1] Write `tests/Battleship.Engine.Tests/AiOpponentTests.cs`: fleet is legal and random per seed, never fires twice at one cell, never sees un-hit ship positions (FR-011, FR-012, FR-013, FR-017)
- [ ] T025 [P] [US1] Write `tests/Battleship.Engine.Tests/SeedReplayTests.cs`: the same seed and shot sequence produce an identical final state and identical event stream (Principle II, research D9)

### Implementation

- [ ] T026 [US1] Implement `ShotResolver` in `src/Battleship.Engine/Rules/ShotResolver.cs`: outcome computation and ship hit bookkeeping, no clock, no ambient state
- [ ] T027 [US1] Implement `TurnEngine.ApplyShot` in `src/Battleship.Engine/Turn/TurnEngine.cs`: guards (status, turn, already-fired), shot append with sequence, event emission, turn alternation, terminal status (FR-008, FR-009, FR-010)
- [ ] T028 [US1] Implement `AiOpponent` in `src/Battleship.Engine/Opponents/AiOpponent.cs`: untried neighbour of the last hit first, else a uniform pick from the complement of `OpponentView.FiredAt`
- [ ] T029 [US1] Implement `TurnEngine.ApplyOpponentTurn` in `src/Battleship.Engine/Turn/TurnEngine.cs` so the AI uses the same entry point as the player (`contracts/engine-api.md`)
- [ ] T030 [US1] Implement `MatchSession` in `src/Battleship.ViewModels/MatchSession.cs`: holds the current `GameState` in memory for the app lifetime, exposes current state and legal actions (FR-027 as split)
- [ ] T031 [US1] Implement `MatchViewModel` in `src/Battleship.ViewModels/MatchViewModel.cs`: expose both boards' display state, forward fire intents, schedule the AI turn after a 0.5–1 s pause and lock input while it resolves (FR-015, FR-020)
- [ ] T032 [US1] Implement the board control in `src/Battleship.App/Controls/BoardView.xaml` + `.xaml.cs`: 10x10 grid of tappable cells with a per-cell accessible name, mapped to a fire command; render column headers A–J and row headers 1–10 so any cell can be named from the labels alone (FR-001, FR-016, SC-008)
- [ ] T033 [US1] Implement `MatchPage` in `src/Battleship.App/Views/MatchPage.xaml`: both boards, status line, result display, bound to `MatchViewModel` (FR-016, FR-019, FR-021)
- [ ] T034 [US1] Wire DI and navigation in `src/Battleship.App/MauiProgram.cs` and `App.xaml.cs`: register `ITurnEngine`, `MatchSession`, `MatchViewModel`, open `MatchPage` with a pre-placed fleet
- [ ] T035 [US1] Checkpoint: `dotnet test tests/Battleship.Engine.Tests/` green and a hand-played match in `src/Battleship.App/Views/MatchPage.xaml` reaches both victory and defeat; no further shots accepted after the result (Independent Test US1)

**Checkpoint**: User Story 1 is the MVP — a complete, playable match.

---

## Phase 4: User Story 2 – Place the fleet manually (Priority: P2)

**Goal**: Drag and rotate five ships into a legal layout, or randomise it, and start only when legal.

**Independent Test**: From a fresh match, place all five ships; illegal placements are refused and
start stays unavailable until the layout is valid.

### Tests first (must fail)

- [ ] T036 [US2] Write `tests/Battleship.Engine.Tests/FleetPlacementTests.cs` for the sequential flow: `Begin` takes the first missing type in fleet order, `Move`/`Rotate` past the edge return the same position with `OutOfBounds`, overlap returns `Overlap`, `Confirm` commits and advances, `Cancel` leaves the ship unplaced, `Randomize` fills only missing ships, `ToLayout` refuses incomplete drafts, `Begin` with no legal origin returns `OutOfBounds` and never clears the draft, `Clear` empties it so placement restarts from the Carrier; plus `PlacementViewModelTests.cs`: Confirm disabled while the pending position is illegal, remaining count reported, start gated (FR-022, FR-023, FR-024, SC-003)

### Implementation

- [ ] T037 [P] [US2] Implement `IFleetPlacement`/`FleetDraft`/`PendingPlacement`/`PlacementResult` in `src/Battleship.Engine/Placement/FleetPlacement.cs` exactly per `contracts/engine-api.md` (`Begin` in fleet order, immutable values, illegal intent returns the previous position, `Confirm` is the only commit, `ToLayout` only for complete legal drafts) (FR-022, FR-024), then `PlacementViewModel` in `src/Battleship.ViewModels/PlacementViewModel.cs` consuming it: pending ship, move/rotate/confirm/cancel commands, `PlacementError` feedback, `CanStart` gate (FR-022, FR-024)
- [ ] T038 [P] [US2] Implement random layout generation in `src/Battleship.Engine/Rules/FleetGenerator.cs` from `IRandomSource`, shared by the AI and the player's randomise action, filling every unplaced ship so a player can skip manual placement entirely (FR-011, FR-023)
- [ ] T039 [US2] Implement `PlacementPage` in `src/Battleship.App/Views/PlacementPage.xaml` per research D11: fleet list showing all five ships with the current one highlighted; the next ship appears already placed at a default legal origin (no drop step), moved by drag/drop (or a tap on a cell as the accessible equivalent), rotated by a `Rotate` button, committed by a `Confirm` button that also places the following ship, plus `Cancel`; a `Randomise` button is available from the moment placement opens (before any ship is committed) and whenever no legal origin exists, beside `Reset`, which clears and restarts from the Carrier instead of clearing by itself, occupied-cell highlight, and an accessible name on every chip, cell and button (FR-022, FR-033)
- [ ] T040 [US2] Show validation messages and the disabled-start reason in `src/Battleship.App/Views/PlacementPage.xaml`, naming how many ships remain (FR-024)
- [ ] T041 [US2] Checkpoint: legal-only placement, randomise works, start gated — verified by `tests/Battleship.Engine.Tests/PlacementViewModelTests.cs` (Independent Test US2)

**Checkpoint**: US1 and US2 both work independently; US2 replaces the pre-placed default.

---

## Phase 5: User Story 3 – Understand the game state at a glance (Priority: P3)

**Goal**: Turn ownership, remaining ships, shot history and what just happened are all readable.

**Independent Test**: Play several turns and confirm turn label, rosters, markers and messages are
accurate and that input is blocked during the AI's turn.

### Tests first (must fail)

- [ ] T042 [US3] Write `tests/Battleship.Engine.Tests/MatchViewModelTests.cs`: turn label follows `TurnChanged`, input disabled while the AI resolves, roster counts track sunk ships, and each cell state maps to a distinct glyph independent of colour (FR-018, FR-020, FR-033)

### Implementation

- [ ] T043 [P] [US3] Implement marker glyph + accessible-name mapping in `src/Battleship.App/Controls/BoardView.xaml.cs`: `•` miss, `✕` hit, `▪` sunk, each with a text label such as "B7 miss" (FR-033, SC-008)
- [ ] T044 [P] [US3] Implement the fleet roster display in `src/Battleship.App/Views/MatchPage.xaml`, distinguishing sunk from afloat ships (FR-018)
- [ ] T045 [US3] Implement status messaging for miss / hit / named sunk ship / whose turn is next, driven by engine events (FR-019)
- [ ] T046 [US3] Bind `IsInputEnabled` to the resolved turn state in `src/Battleship.App/Views/MatchPage.xaml` so taps during the AI pause are ignored without consuming a turn (FR-020)
- [ ] T047 [US3] Verify the portrait layout of `src/Battleship.App/Views/MatchPage.xaml` at 360x640 logical pixels: both boards, both rosters and the turn indicator visible without scrolling (SC-006)
- [ ] T048 [US3] Checkpoint: state readable, input locked correctly — verified by `tests/Battleship.Engine.Tests/MatchViewModelTests.cs` (Independent Test US3)

**Checkpoint**: All three stories work independently.

---

## Phase 6: User Story 4 – Continue after a match ends (Priority: P4)

**Goal**: A launch home screen, rematch, session tally, and the ability to abandon a match.

**Independent Test**: Launch the app and confirm home offers a new match with no quit action; finish
a match, rematch with boards reset, tally incremented; abandon a match and confirm nothing is recorded.

### Tests first (must fail)

- [ ] T049 [US4] Write `tests/Battleship.Engine.Tests/SessionTests.cs`: tally increments only on completed matches, rematch yields a fresh state, abandon records nothing and clears the match, home reports no record before the first completed match (FR-025, FR-026, FR-032, FR-034)

### Implementation

- [ ] T050 [P] [US4] Implement `SessionRecord` in `src/Battleship.ViewModels/SessionRecord.cs`: wins, losses, matches played, in memory only, with an "empty" state for a device that has never completed a match (FR-026, FR-034)
- [ ] T051 [US4] Implement rematch and tally update in `src/Battleship.ViewModels/MatchSession.cs`: new `GameState`, prior result counted exactly once (FR-025, FR-026)
- [ ] T052 [P] [US4] Implement `src/Battleship.App/Views/HomePage.xaml` (launch screen: start a new match, session record once one exists, no quit action — FR-034) and `ResultPage.xaml` (outcome, rematch, session record — FR-021, FR-026)
- [ ] T053 [US4] Implement the abandon action in `src/Battleship.ViewModels/MatchSession.cs` + `MatchPage.xaml`: discard state and any pending AI turn, no tally change, no resume offer on next launch (FR-032)
- [ ] T054 [US4] Checkpoint: rematch, tally and abandon behave as specified, and home is the launch screen — verified by `tests/Battleship.Engine.Tests/SessionTests.cs` (Independent Test US4)

**Checkpoint**: all four stories independently functional.

---

## Phase 7: Polish & Cross-Cutting Concerns

- [ ] T055 [P] Add the SC-005 matrix: 20 scripted matches over varied layouts in `tests/Battleship.Engine.Tests/ScriptedMatchTests.cs`, asserting the correct result every time
- [ ] T056 [P] Add a schema conformance test in `tests/Battleship.Engine.Tests/SchemaConformanceTests.cs` validating `GameStateSerializer` output against `contracts/state-schema.json`
- [ ] T057 [P] Confirm every project under `src/` and `tests/` builds warning-clean with warnings-as-errors, and no commented-out code or debug output is committed (constitution quality gates)
- [ ] T058 [P] Accessibility pass on `src/Battleship.App/Views/PlacementPage.xaml`, `MatchPage.xaml` and `ResultPage.xaml`: accessible name per interactive element, markers distinguishable in greyscale, and placement completable with a screen reader without any drag gesture (FR-033, research D11, constitution constraints)
- [ ] T059 Run `quickstart.md` V1–V6 on an Android emulator and record pass/fail per scenario; `dotnet build` and `dotnet test` green

---

## Dependencies & Execution Order

### Phase dependencies

- **Setup (T001–T008)**: no dependencies, start immediately
- **Foundational (T009–T021)**: needs Setup; **blocks all stories**
- **US1 (T022–T035)**: needs Foundational; delivers the MVP
- **US2 (T036–T041)**, **US3 (T042–T048)**, **US4 (T049–T054)**: need Foundational; each is independently testable and can run in parallel with the others once US1's engine surface exists
- **Polish (T055–T059)**: needs all four stories

### Story dependencies

- **US1**: none beyond Foundational (AI and shot resolution are its own work)
- **US2**: replaces US1's pre-placed default; no engine change beyond `FleetGenerator` (T038)
- **US3**: reads the same `GameState`; adds display state only
- **US4**: wraps the match lifecycle; touches `MatchSession`, which US1 creates (T030). Its home screen (T052) becomes the launch surface, so US4 also changes the app's entry navigation that T034 set up — that is the one deliberate cross-story edit

### Within each story

- Tests written and seen to fail before the implementation task they cover (Principle IV)
- Models before services, services before views, views before wiring
- Each story ends at its checkpoint before the next priority begins

### Parallel opportunities

- Setup: T003, T004, T005 in parallel (three projects, three files)
- Foundational: T010–T014 and T017–T018 in parallel (disjoint files)
- US1 tests: T022–T025 all in parallel
- US2/3/4 test-writing can proceed in parallel with each other once Foundational is green
- Polish: T055–T058 all in parallel

```bash
# Foundational, once T009's tests are written and failing:
Task: "Implement Coordinate in src/Battleship.Engine/Model/Coordinate.cs"            # T010
Task: "Implement ShipType in src/Battleship.Engine/Model/ShipType.cs"                # T011
Task: "Implement Ship record in src/Battleship.Engine/Model/Ship.cs"                 # T012
Task: "Implement GameEvent and TurnResult in src/Battleship.Engine/Turn/"            # T018
```

---

## Implementation Strategy

### MVP first (User Story 1 only)

1. Phase 1 (T001–T008): scaffolding, headless build/test loop
2. Phase 2 (T009–T021): entities, validator, `StartMatch`, serializer — all green
3. Phase 3 (T022–T035): rules, AI, match screen
4. **Stop and validate** with US1's independent test
5. That is a shippable single-player game, launched straight into a match

### Incremental delivery

1. Setup + Foundational → foundation ready
2. + US1 → playable match (MVP)
3. + US2 → manual placement
4. + US3 → readable state, accessibility
5. + US4 → home screen, rematch, tally, abandon
6. Polish → quickstart verification, SC-005 matrix

### Task allocation

Because every rule lives in the engine and every display decision lives in the ViewModels project,
two people can work in parallel without touching the same files: one on `Battleship.Engine` tests and
implementation, one on `Battleship.ViewModels` and XAML. Nothing in the app project contains a rule.

---

## Notes

- `[P]` marks tasks with no shared file and no incomplete dependency
- `[US#]` maps each task to a user story for traceability; Setup, Foundational and Polish carry none
- FR/SC references point at `spec.md`; AC-1..AC-3 point at `plan.md`
- Every task is specific enough to complete without further context: one file, one outcome
- Commit after each task or logical group; keep `master` building and testing clean
