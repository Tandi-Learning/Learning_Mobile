# Implementation Plan: Battleship Mobile Game

**Branch**: `001-battleship-mobile-game` | **Date**: 2026-11-30 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `/specs/001-battleship-mobile-game/spec.md`

## Summary

Replace the sample project-management experience with a single-player Battleship game inside the
existing .NET MAUI app. The player places a five-ship fleet on their own 10×10 grid, takes turns
firing at a concealed enemy grid, and plays against one of two computer opponents (Normal: no
strategy; Hard: hunts adjacent to unresolved hits and searches on a spread-out pattern). One match
can be saved and resumed, completed matches feed a device-local record screen, and nothing requires a
network connection.

Technical approach: the rules, AI and statistics live in a new device-free `Battleship.Core` (net10.0)
library so they are unit-testable with xUnit; the MAUI project keeps views, page models, SQLite
repositories and platform feedback. `MatchService` starts a match by seeding the computer's board with
`FleetPlacer.TryRandomLayout` from an injected `Random` and handing both boards to
`GameEngine.CreateMatch`, so the opponent's fleet is never a hidden branch inside the engine. The
in-progress match is persisted as a single versioned JSON snapshot row; completed matches are rows in a
second table.

## Technical Context

**Language/Version**: C# 13 on .NET 10 (`net10.0-android` API 21+, `net10.0-ios` 15+, `net10.0-maccatalyst` 15+, `net10.0-windows10.0.19041.0`); pure logic targets plain `net10.0`.

**Primary Dependencies**: Existing only — `Microsoft.Maui.Controls`, `CommunityToolkit.Mvvm` 8.3.2 (`[ObservableProperty]`, `[RelayCommand]`), `CommunityToolkit.Maui` 12.3.0, `Microsoft.Data.Sqlite.Core` 8.0.8 with `SQLitePCLRaw.bundle_green` 2.1.10, `Microsoft.Extensions.Logging`. No new runtime package. Test-only: `xunit`, `xunit.runner.visualstudio`, `Microsoft.NET.Test.Sdk`.

**Storage**: SQLite file `AppSQLite.db3` at `FileSystem.AppDataDirectory` through the existing `Data/Constants.DatabasePath`. Two new tables: `SavedMatch` (one row, JSON snapshot) and `MatchRecord` (one row per completed match). Sound/haptics flags use `Preferences`.

**Testing**: xUnit in `tests/Battleship.Tests` (new project). Rules, fleet placement, both target selectors and statistics are tested without a device; repositories are tested against a temporary SQLite file. UI behaviour is verified manually on device.

**Target Platform**: Mobile app — Android, iOS, Mac Catalyst, Windows; phones and tablets, portrait and landscape, smallest supported width 360 logical pixels.

**Project Type**: Mobile app (MAUI single-project) plus one pure-logic class library and one test project.

**Performance Goals**: Every shot result visible within 1 s of the tap on a mid-range phone (FR-025, SC-003); first shot reachable within 60 s of launch (SC-001); 200 board cells bound at once with no measurable input lag.

**Constraints**: Fully offline (FR-019); no network calls, no accounts. Concealment of un-hit enemy cells is a requirement (FR-001), not a presentation choice. Difficulty is fixed per match (Normal/Hard). Screen-reader complete (FR-021, SC-004), non-colour results (FR-022), largest system font size without clipping (FR-024, SC-006). Hard opponent averages ≤65 shots (SC-007). Existing `TreatWarningsAsErrors` is not set in the repository and this plan does not enable it (recorded as a deviation in Complexity Tracking); new code must still build with zero warnings.

**Scale/Scope**: 4 screens (home, placement, battle, record), 2 boards × 100 cells, 5 ships per fleet, 1 saved match, 1 seeded `Random` per service instance, 25 functional requirements.

**No `NEEDS CLARIFICATION` remains**: the spec records the two-difficulty decision (Clarifications, Session 2026-11-22) and concealment (FR-001).

## Constitution Check

*GATE: Must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle / constraint | Gate | Result |
|---|---|---|
| I. Layered MVVM, One Responsibility | `Pages → PageModels → Data / Services → Models`; Core holds plain C# types and references no MAUI type; page models never open `SqliteConnection` or build SQL; one page model per screen | PASS — `Battleship.Core` depends on nothing, the app references it one-way, and every SQL statement stays in `Data/*Repository` |
| II. Testable by Construction (NON-NEGOTIABLE) | xUnit project added to `Battleship.slnx` (resolves `TODO(TEST_PROJECT)`); every branch of rules/AI/stats tested; no device, no wall clock, no `Preferences` in tests; RNG injected | PASS — `Random` and `ITargetSelector` are constructor inputs; the computer's fleet comes from an injected `Random`, never `Random.Shared` inside Core; `Task.Delay` pacing lives in the page model, never in Core |
| III. Analyzer-Clean, Nullable-Safe | `Nullable` enabled; no `null!`; no `.Result`/`.Wait()`/`async void` outside handlers; all SQL parameterized; failures through `IErrorHandler` | PASS with one tracked deviation — repositories follow the existing `@name` parameter pattern, SQLite failures surface through `ModalErrorHandler`, and the `TreatWarningsAsErrors` gap is recorded in Complexity Tracking |
| IV. Maintainable by Default | Fewest moving parts; one source of truth per concept; additive `CREATE TABLE IF NOT EXISTS`; new dependency needs justification | PASS — no new runtime package; boards are derived from ships plus shots so cell state is never stored twice; schema lives in repository `Init` methods |
| V. Async-Safe, Accessible Mobile UI | Awaited I/O with `IsBusy`; re-entry guards; accessible names on every control; `AppThemeBinding` colours; no clipping | PASS — each cell carries `AutomationProperties` text, results are announced through `SemanticScreenReader`, layouts are star-sized |
| Platform: single project | Deviation recorded | TRACKED — see Complexity Tracking (a second, testable assembly is required because a `net10.0` test project cannot reference a multi-targeted MAUI project) |

Gate result: **PASS with two tracked deviations** (the `Battleship.Core` assembly and the unset `TreatWarningsAsErrors`). No unresolved clarification.

## Project Structure

### Documentation (this feature)

```text
specs/001-battleship-mobile-game/
├── plan.md              # This file (/speckit.plan command output)
├── research.md          # Phase 0 output (/speckit.plan command)
├── data-model.md        # Phase 1 output (/speckit.plan command)
├── quickstart.md        # Phase 1 output (/speckit.plan command)
├── contracts/
│   └── game-engine.md   # Phase 1 output (/speckit.plan command)
└── tasks.md             # Phase 2 output (/speckit.tasks command - NOT created by /speckit.plan)
```

### Source Code (repository root)

```text
Battleship.slnx                        # add Battleship.Core and tests/Battleship.Tests
Battleship.csproj                      # MAUI app: exclude the two new folders from its default
                                       # globs (<Compile Remove="Battleship.Core/**" />,
                                       # <Compile Remove="tests/**" />) and reference Core

Battleship.Core/                       # new: net10.0, no MAUI types
├── Battleship.Core.csproj
├── Game/
│   ├── Coordinate.cs                  # row/column, "C7" label, parsing
│   ├── Difficulty.cs                  # Normal, Hard
│   ├── MatchPhase.cs                  # Placement, PlayerTurn, ComputerTurn, Finished
│   ├── Orientation.cs                 # Horizontal, Vertical
│   ├── ShipKind.cs                    # named lengths 5,4,3,3,2
│   ├── Ship.cs                        # anchor, cells, hits, IsSunk
│   ├── Board.cs                       # 10×10, cells derived from ships + shots
│   ├── BoardSide.cs                   # Player or Computer
│   ├── Shot.cs                        # target, firing side, outcome, order
│   ├── ShotOutcome.cs                 # Miss, Hit, Sunk
│   ├── MatchState.cs                  # both boards, difficulty, phase, turn count, winner
│   ├── FleetPlacer.cs                 # placement validation, rotation, random layout
│   └── GameEngine.cs                  # CreateMatch, FireAt, sunk resolution, winner detection
├── Ai/
│   ├── ITargetSelector.cs
│   ├── NormalTargetSelector.cs        # uniform choice over untargeted cells
│   └── HardTargetSelector.cs          # adjacency hunt + parity search
└── Stats/
    ├── MatchRecord.cs
    ├── MatchStatistics.cs             # played, wins, losses, rate, average, fewest
    ├── Outcome.cs                     # Win or Loss
    └── StatsCalculator.cs             # Summarize(records) -> MatchStatistics

Data/
├── MatchRepository.cs                 # new: SavedMatch snapshot upsert/read/delete
├── MatchRecordRepository.cs           # new: append and list completed matches
└── JsonContext.cs                     # add persisted-match serializable types

Services/
├── MatchService.cs                    # new: engine + persistence + records orchestration
└── Feedback/
    ├── IFeedbackService.cs            # new
    ├── FeedbackService.cs             # new: reads Preferences, delegates to platform part
    └── FeedbackService.Platform.cs    # new: #if system-sound and haptic calls

Models/
└── BoardCellViewModel.cs              # new: display state + accessibility text per cell

PageModels/
├── HomePageModel.cs                   # new: resume offer, difficulty pick, settings, stats teaser
├── PlacementPageModel.cs              # new: ship list, rotate, random layout, confirm
├── BattlePageModel.cs                 # new: player shot, computer reply, announcements
└── RecordPageModel.cs                 # new: statistics

Pages/
├── HomePage.xaml(.cs)                 # new
├── PlacementPage.xaml(.cs)            # new
├── BattlePage.xaml(.cs)               # new
├── RecordPage.xaml(.cs)               # new
└── Controls/
    ├── BoardView.xaml(.cs)            # new: reusable 10×10 board, one cell template
    └── (existing sample pages stay on disk, unregistered from the shell)

AppShell.xaml                          # flyout contents become Home and Record; keep the theme footer
AppShell.xaml.cs                       # keep SNACKBAR/TOAST helpers; register the "placement" and
                                       # "battle" routes
MauiProgram.cs                         # register repositories, MatchService, feedback and the four
                                       # page models
Resources/Styles/Colors.xaml           # add board colours as light/dark pairs
Data/Constants.cs                      # unchanged database path; table names stay in repositories

tests/Battleship.Tests/
├── Battleship.Tests.csproj            # new: net10.0, xunit
├── FleetPlacerTests.cs
├── GameEngineTests.cs
├── NormalTargetSelectorTests.cs
├── HardTargetSelectorTests.cs         # includes the ≤65-shot simulation over seeded layouts
├── StatsCalculatorTests.cs
└── MatchRepositoryTests.cs            # temporary SQLite file
```

**Structure Decision**: Single MAUI application plus one pure `Battleship.Core` library and one
`Battleship.Tests` project, both added to `Battleship.slnx`. The app keeps the existing root-folder
layout (`Models`, `Data`, `PageModels`, `Pages`, `Services`, `Resources`); Core mirrors the rules
domain (`Game`, `Ai`, `Stats`). Because the MAUI project globs `**/*.cs` from the repository root, the
two new folders are excluded from its default items — otherwise their sources would compile into the
app as well.

## Complexity Tracking

| Violation | Why Needed | Simpler Alternative Rejected Because |
|-----------|------------|-------------------------------------|
| Second application assembly `Battleship.Core` (constitution platform section says single project) | Principle II is non-negotiable: business logic must be testable without a device. A `net10.0` xUnit project cannot reference the multi-targeted MAUI project, so the rules must live in a plain `net10.0` assembly both projects can consume. | Link-compiling the same `.cs` files into the test project (`<Compile Include="../../Game/**">`) compiles each file twice, breaks IDE navigation and gives no guarantee the app and tests see the same assembly; adding tests inside the MAUI project cannot run on a build agent without a platform workload. |
| `tests/Battleship.Tests` project | Required by Principle II and `TODO(TEST_PROJECT)` in the constitution. | No test project keeps the constitution's testable-by-construction gate permanently red. |
| Sample project-management screens left in `Pages`/`PageModels` but unregistered | Spec puts them out of scope; deleting another feature's screens inside this feature would mix unrelated changes into the diff. | Deleting them now is safer for dead-code purity but destroys working sample code the user may still want; it is recorded as a follow-up cleanup instead. |
| `TreatWarningsAsErrors` stays unset (Principle III expects it on in CI) | The repository does not set it, and existing sample screens emit warnings this feature must not fix or silence. | Enabling it solution-wide now would fail the build on pre-existing sample-screen warnings unrelated to this game, and cleaning or suppressing those warnings inside this feature would mix unrelated changes into the diff. Cliff: new game code ships warning-free (T060) and the property is enabled for `Battleship.Core` and `Battleship.Tests` once the sample screens are retired. |

## Call paths

Paths are relative to the project root (`Battleship/`). The project folder sits inside a parent git
repository, so `check_plan.py` resolves citations correctly only with `--root .` run from the project
root.

```calls Launch into the home screen
  CreateMauiApp() @ MauiProgram.cs:9
+   AddGameScreens() **new** @ Services/ServiceRegistration.cs
+     AppearingAsync() **new** @ PageModels/HomePageModel.cs
+       ResumeAsync() **new** @ Services/MatchService.cs
+         GetSavedAsync() **new** @ Data/MatchRepository.cs
```

```calls Fire, reply, and persist one turn
+ FireAsync() **new** @ PageModels/BattlePageModel.cs
+   FireAt() **new** @ Battleship.Core/Game/GameEngine.cs
+     ChooseTarget() **new** @ Battleship.Core/Ai/HardTargetSelector.cs
+   SaveAsync() **new** @ Services/MatchService.cs
+     UpsertAsync() **new** @ Data/MatchRepository.cs
```

```calls Read the record screen
+ AppearingAsync() **new** @ PageModels/RecordPageModel.cs
+   RecordAsync() **new** @ Services/MatchService.cs
+     ListAsync() **new** @ Data/MatchRecordRepository.cs
+       Summarize() **new** @ Battleship.Core/Stats/StatsCalculator.cs
```

## States

```states one match
Menu: Home screen, no match open. (start) shows placement
Placing: Player arranges the fleet before the first shot. shows placement
PlayerTurn: Player fires at the concealed enemy grid. shows battle
ComputerTurn: Computer is choosing and resolving a shot. shows battle
Finished: One fleet is destroyed and the winner is shown. (final) shows battle
Menu -> Placing: new game with a chosen difficulty
Placing -> Menu: abandon before confirming
Placing -> PlayerTurn: confirm fleet
PlayerTurn -> ComputerTurn: player shot resolved
ComputerTurn -> PlayerTurn: reply resolved
PlayerTurn -> Finished: enemy fleet sunk
ComputerTurn -> Finished: player fleet sunk
grid:
Menu | Placing | PlayerTurn | Finished
.    | .       | ComputerTurn | .
```
note: Finished returns to Menu or starts a new Placing through rematch.

## Screens

```screen placement Place your fleet
title: Place your fleet
row:
  chip: Carrier 5 (new)
  chip: Battleship 4 (new)
  chip: Cruiser 3 (new)
  chip: Submarine 3 (new)
  chip: Destroyer 2 (new)
text: Tap a ship, then a cell, to place it. (new)
row:
  button: Rotate (new)
  button: Random layout (new)
  button: Confirm fleet (new) (1)
text: Ships may touch each other. (new)
```
1: **Confirm is the only way into battle.** It stays disabled until all five ships are placed (FR-006) and the battle route is unreachable before it.

```screen battle The battle
title: Your fleet and the enemy fleet
row:
  text: Your grid (new)
  text: Enemy grid, ships concealed (new)
row:
  text: Difficulty: Hard (new) (1)
  text: Turn 7 (new) (2)
text: C7 hit. Cruiser sunk. (3)
text: Computer is thinking (4)
list: Rematch | Home (new) (5)
```
1: **Difficulty never changes mid-match.** It is chosen before the first shot and only a new match can change it.
2: **Turn N counts completed player shots** (`MatchState.TurnCount`), not the number of individual shots fired by both sides.
3: **One line of live feedback.** Every shot, sunk ship and rejection is written here and announced to the screen reader.
4: **Shown only during the computer's turn.** The boards stay visible and input stays responsive while it is displayed.
5: **Rematch keeps the difficulty preselected** but lets the player change it before the first shot (FR-012).

## Design Artifacts

- [research.md](./research.md) — Phase 0 decisions: assembly split, board rendering, snapshot persistence, RNG injection, both target selectors, turn pacing, sound/haptics, settings storage, statistics, announcements, smallest-screen layout.
- [data-model.md](./data-model.md) — entities (`Coordinate`, `ShipKind`, `Ship`, `Board`, `Shot`, `MatchState`, `MatchRecord`), SQLite schema, snapshot JSON v1, validation rules, lifecycle.
- [contracts/game-engine.md](./contracts/game-engine.md) — `GameEngine`, `FleetPlacer` (+ `PlacementResult`), `PlacementPageModel`, `ITargetSelector`, `StatsCalculator`, `MatchService`, `IMatchStore`, repository and feedback contracts with their invariants.
- [quickstart.md](./quickstart.md) — build, test and fourteen manual validation runs mapped to the success criteria.
- [tasks.md](./tasks.md) — 60 tasks in seven phases; Phases 1–2 plus US1 are the MVP.

## Post-Design Constitution Check

*Re-check after Phase 1 design.*

- **I. Layering** — the contracts keep `Battleship.Core` free of MAUI and SQLite types; `MatchService` is the only collaborator that touches both a repository and the engine. PASS.
- **II. Testability** — every decision in research.md names the seam a test controls (`Random`, `ITargetSelector`, `IMatchStore`, injected clock-free pacing), and the computer's fleet is seeded through the injected `Random` instead of a static one. PASS.
- **III. Analyzer-clean** — repositories use `@name` parameters only; no `.Result`; SQLite exceptions surface through `IErrorHandler`; the unset `TreatWarningsAsErrors` remains the one tracked deviation. PASS with deviation.
- **IV. Maintainable** — one snapshot row rather than normalised shot tables, board cells derived rather than stored, no new runtime dependency, one owner per enum. PASS.
- **V. Async-safe, accessible** — one cell template with `AutomationProperties` text, announced results, theme-aware board colours, star-sized grids. PASS.
- Deviations unchanged: the `Battleship.Core` assembly and `TreatWarningsAsErrors`, both tracked above.

## Done When (this plan)

- [x] Ambiguity-free Technical Context (no `NEEDS CLARIFICATION`)
- [x] Constitution Check passed before and after design
- [x] research.md, data-model.md, contracts/, quickstart.md written
- [x] tasks.md produced by `/speckit.tasks` and cross-checked by `/speckit.analyze`
