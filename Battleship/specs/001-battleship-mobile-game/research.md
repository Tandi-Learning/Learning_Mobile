# Phase 0 Research: Battleship Mobile Game

Every item below was an open technical choice in the spec. Each records the decision, why it wins in
this codebase, and what was rejected.

## 1. Where the rules live

**Decision**: A new `Battleship.Core` (`net10.0`) class library holds `Coordinate`, `Ship`, `Board`,
`MatchState`, `FleetPlacer`, `GameEngine`, the two target selectors and `StatsCalculator`. The MAUI
project references it.

**Rationale**: Principle II requires logic that runs without a device. A `net10.0` xUnit project cannot
reference a project that only targets `net10.0-android|ios|maccatalyst|windows`, so the rules need a
plain-TFM assembly. Core also enforces Principle I mechanically: it cannot reference MAUI, Shell,
`Preferences` or SQLite because those packages are absent from its project file.

**Alternatives considered**:
- *Rules inside `Battleship.csproj`, tested by link-compiling sources*: compiles every file twice, no
  assembly identity, IDE navigation and coverage break.
- *Rules inside the MAUI project with tests run only on a device/emulator*: fails the constitution's
  "without a device, an emulator, or a UI" rule and cannot run in CI.
- *Separate `Battleship.Core` targeting the same platform TFMs*: still unreferenceable from a plain test
  project, and adds workload requirements for no benefit.

Note: because the MAUI project globs `**/*.cs` from the repository root, `Battleship.Core/**` and
`tests/**` must be removed from its default `Compile`, `None` and `MauiXaml` items.

## 2. Board rendering

**Decision**: One reusable `BoardView` (`ContentView`) containing a fixed 10×10 `Grid` of 100 `Button`
cells in a `BindableLayout`-free, generated `Grid`, each bound to a `BoardCellViewModel` (text for hit,
miss, ship, concealed; plus accessibility text). Both boards use the same control with different
templates/settings.

**Rationale**: 2 × 100 real controls is well within a mid-range phone's budget and gives every cell a
native accessibility node, a 44 dp tap target, `AutomationProperties.Name` with "C7, hit", and reliable
focus order — FR-021/SC-004 depend on exactly that. Buttons also work with `SemanticScreenReader`
announcements and dynamic type without custom drawing.

**Alternatives considered**:
- *`GraphicsView` custom drawing*: fastest to paint, but produces a single accessibility node, so a
  screen-reader user cannot address a cell. Rejected.
- *`CollectionView` with 10 columns*: virtualisation adds recycling bugs for 100 cells and its
  accessibility tree is less predictable for grid semantics. Rejected.
- *`ImageButton` with sprite images*: ships/results as art would need assets that do not exist and would
  break FR-022 (shape/text, not colour alone) unless text were overlaid anyway.

## 3. Persisting the in-progress match

**Decision**: A single-row `SavedMatch` table (`ID CHECK (ID = 1)`, `SchemaVersion`, `StateJson`,
`UpdatedUtc`). `StateJson` is the serialised `MatchState` produced by source-generated
`System.Text.Json` (extending the existing `Data/JsonContext.cs`). Written after every resolved turn;
deleted on abandon, completion and incompatible-version detection.

**Rationale**: The spec allows exactly one resumable match (Assumptions) and requires the state after
every turn (FR-015). One row with one JSON document is atomic, has no partial-write window between
boards and shots, and cannot get out of step with itself. `SchemaVersion` gives the "earlier app
version, incompatible shape" case (Edge Cases) a single comparison instead of a migration path.
Board cell state is *derived* from ships plus shots, so the snapshot stores ships and shots only —
one source of truth (Principle IV).

**Alternatives considered**:
- *Normalised `Board`/`Ship`/`Shot` tables*: 200+ rows rewritten per turn, multi-statement writes that
  can fail halfway, and no benefit because the snapshot is never queried by field.
- *Preferences/files*: `Preferences` is for coarse flags (constitution) and a growing JSON string in it
  has no size discipline; loose files add a second storage mechanism.
- *Reusing the sample `SeedDataService`/`Preferences` seeding*: unrelated to game state.

## 4. Difficulty and target selection

**Decision**: `Difficulty` is `Normal` or `Hard`; `ITargetSelector.ChooseTarget(Board enemyBoard, Random random)`
is implemented by two classes.
- `NormalTargetSelector`: uniform pick from untargeted cells, ignoring every previous hit (FR-014).
- `HardTargetSelector`: keeps unresolved hits; while any exist it targets the neighbours of the most
  recent unresolved hit (extending a line when two hits are collinear), skipping already-targeted cells;
  otherwise it picks from untargeted cells on a checkerboard parity, excluding cells that no remaining
  ship could occupy.

**Rationale**: This is the smallest implementation that satisfies FR-014's two behaviours and SC-007's
≤65-shot average, and it is fully deterministic given a seeded `Random`, so the shot budget can be
asserted in a test over fixed layouts.

**Alternatives considered**:
- *Probability-density / Monte-Carlo targeting*: reaches ~40 shots but is far more code than the two
  documented levels need and is hard to explain in a spec acceptance test. YAGNI.
- *Three levels (adding a Medium)*: explicitly removed by the spec clarification of 2026-11-22.
- *A single selector with an `if (hard)` inside*: violates one-responsibility and makes the ≤65-shot
  test conditional rather than direct.

## 5. Randomness and determinism

**Decision**: Selectors and `FleetPlacer` take `Random` as a parameter (page-model scope passes
`Random.Shared`). Tests pass `new Random(seed)`.

**Rationale**: Principle II forbids nondeterministic tests. Injecting a `Random` instance is the least
mechanism that achieves it; no interface wrapper is needed because `Random` is already an abstraction
point that fakes can subclass.

**Alternatives considered**: `IRandomSource` abstraction (an extra seam with one real implementation —
YAGNI until a second consumer appears); static `Random.Shared` inside Core (untestable).

## 6. Turn pacing and input during the computer's turn

**Decision**: `BattlePageModel` resolves the player shot synchronously through the engine, persists,
then sets `IsComputerThinking` and awaits a fixed short delay (≈600 ms) before calling the selector and
resolving the reply. Firing is blocked while it is true; the boards, scrolling and navigation stay
responsive.

**Rationale**: FR-025 wants the computer's turn visible and the UI responsive; an instantaneous reply
reads as a bug and hides whose turn it is. The delay is a page-model concern, so Core stays free of
timing and tests never sleep.

**Alternatives considered**: no delay (confusing, and the "thinking" state would flash); configurable
speed setting (unrequested feature); `Task.Delay` inside the engine (pollutes testable logic with
wall-clock time).

## 7. Sound and haptics

**Decision**: `IFeedbackService` with `PlayHit()`, `PlayMiss()`, `PlaySunk()` and the `SoundEnabled` /
`HapticsEnabled` properties — one method per game event, matching
[contracts/game-engine.md](./contracts/game-engine.md). Each method applies the platform sound and the
haptic independently, so a vib-only setting still fires when sound is off. The implementation reads the
two `Preferences` flags and delegates to a small platform-specific part:
Android `AudioManager`/`ToneGenerator` + `HapticFeedback`, iOS `AudioToolbox` system sound +
`HapticFeedback`, Windows `SystemSounds` + `HapticFeedback`. No audio assets are added.

**Rationale**: The constitution restricts new dependencies and no audio package exists in the project.
Short system sounds and MAUI's built-in `HapticFeedback` cover FR-023 without shipping media files or a
media player. Platform code stays in one `#if`-guarded file, as the constitution requires.

**Alternatives considered**: `CommunityToolkit.Maui.MediaElement` (already referenced but built for
media playback; per-shot source changes and latency make it a poor click sound), `Plugin.Maui.Audio`
(new dependency, untested on all four targets), bundled `.wav` assets (need files, decode, and platform
audio APIs anyway).

## 8. Settings storage

**Decision**: `Preferences` keys `sound_enabled` and `haptics_enabled`, default `true`.

**Rationale**: The constitution allows `Preferences` for coarse app-level flags, which is exactly what
two booleans are. FR-023 only asks that they persist across launches.

**Alternatives considered**: a settings table (schema and migration cost for two booleans); constants
in code (does not persist).

## 9. Statistics

**Decision**: `MatchRecordRepository.ListAsync()` returns completed records; `StatsCalculator` in Core
computes played, wins, losses, win rate, average player shots per win and fewest shots in a win.

**Rationale**: SQL aggregates would duplicate a rule that also needs testing, and one query keeps the
repository thin. Averaging only over wins matches FR-018's wording ("average shots per win") and gives
the record screen a value that is always defined for zero wins (shown as "—").

**Alternatives considered**: aggregate SQL (`AVG`, `COUNT` with `CASE`) — untestable without a database
and duplicated for the empty-record case; storing precomputed counters — drifts from the rows.

## 10. Results and announcements

**Decision**: Hit, miss and sunk are conveyed by both a glyph/word in the cell and the colour pair
(FR-022); each resolved shot is announced with `SemanticScreenReader.Announce("<coord>: hit" / "miss" /
"<ship> sunk")`, and each cell's `AutomationProperties.Name` carries coordinate plus state.

**Rationale**: Colours alone fail FR-022 and SC-004; MAUI's built-in screen-reader announcement needs no
new dependency. Announcements are also the only way a screen-reader user learns the computer's shot
result on their own grid.

**Alternatives considered**: toast/snackbar for results (missed by screen readers on Windows, per the
existing `DisplayToastAsync` comment); a live-region style label only (single line, no per-cell state).

## 11. Layout on the smallest phone

**Decision**: Both boards are star-sized inside a vertically scrollable page: each board is a square
`Grid` (`AspectRatio 1`) whose 10 columns and 10 rows are `*`, with labels A–J above and 1–10 beside;
in landscape the two boards sit side by side in a `Grid` with two `*` columns.

**Rationale**: Star sizing and aspect ratio scale to 360 dp without hard-coded pixels, which is what
FR-024/SC-006 measure; the landscape switch avoids two 10×10 boards stacked into a scroll.

**Alternatives considered**: fixed pixel cells (clip at large font sizes and on small screens);
a single `Grid` capped by `HeightRequest` (breaks on rotation); horizontal scrolling (unreachable
columns for screen-reader users).
