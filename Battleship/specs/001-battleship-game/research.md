# Phase 0 Research: Battleship – Single Player vs. AI

**Feature**: `001-battleship-game` | **Date**: 2026-11-12 | **Plan**: [plan.md](./plan.md)

The Technical Context in `plan.md` had no `NEEDS CLARIFICATION` items left open, so this phase
records the decisions behind the choices already made and the alternatives rejected. Every decision
below is constrained by the constitution: Principle I (UI-independent engine), II (determinism),
III (multiplayer-ready), IV (test-first), V (smallest increment).

## D1. Rules engine as a separate `net10.0` class library

- **Decision**: `src/Battleship.Engine` targets plain `net10.0`, references no MAUI or platform
  assembly, and is exercised from the desktop CLI by `dotnet test`.
- **Rationale**: Principle I is non-negotiable and states the target framework explicitly. A single
  MAUI project cannot be tested headless, so the split is required rather than stylistic.
- **Alternatives considered**: rules inside the MAUI project with unit tests referencing the platform
  TFM (rejected — tests would need a device/emulator and violate Principle IV); partial classes
  shared between projects (rejected — XAML compile targets leak into the shared code).

## D2. Seeded randomness behind an interface

- **Decision**: `IRandomSource` with `int Next(int maxExclusive)`; the production implementation wraps
  `System.Random` created from an explicit seed. Seed is chosen once per match and stored in state.
- **Rationale**: Principle II forbids ambient generators. Injecting a source keeps fleet placement and
  AI choice reproducible, so a recorded seed replays a whole match.
- **Alternatives considered**: `Random.Shared` (rejected — untestable, non-reproducible); a custom PRNG
  (rejected — new code to test for no gain); `Guid`-derived seeds (rejected — forbidden by Principle II).

## D3. State serialization with `System.Text.Json`

- **Decision**: explicit DTO records in `Battleship.Engine.Serialization` + `JsonSerializerOptions`
  with `WriteIndented` off and a fixed property-naming policy; `schemaVersion` field in the payload.
- **Rationale**: AC-2 requires lossless round-trip; `System.Text.Json` is in-box (no dependency to
  justify) and inspectable. The version field costs one property and is what v2 resume will need.
- **Alternatives considered**: `MemoryPack`/`MessagePack` (rejected — extra dependency for a state of a
  few kilobytes); source-generated STJ contexts (deferred — trimming is not a v1 constraint, and it
  adds build complexity); `BinaryFormatter` (rejected — obsolete and unsafe).

## D4. AI opponent: random legal targeting with an adjacent follow-up queue

- **Decision**: `AiOpponent` keeps a queue of untried neighbours of the last hit(s). When the queue is
  empty it picks uniformly among all un-fired cells. It never repeats a cell (FR-012) and sees only
  shot results, never ship positions (FR-017).
- **Rationale**: matches FR-014's fixed difficulty and the Assumptions note; a queue plus a set of
  fired cells is a few dozen lines, and every branch is deterministically testable.
- **Alternatives considered**: full hunt/target with parity filtering (rejected — measurably stronger
  but contradicts "simple", and adds a rule with no requirement behind it); probability density
  solver (rejected — Principle V); purely random with no follow-up (rejected — explicitly ruled out by
  the clarification of 2026-11-10).

## D5. Board rendering: 10x10 MAUI `Grid` of tappable cells

- **Decision**: each board is a `Grid` of 100 cell views, each with a `TapGestureRecognizer`, an
  `AutomationProperties.Name` such as "B7 miss", and a shape glyph (`•` miss, `✕` hit, `▪` sunk).
- **Rationale**: FR-033 requires shape-distinguishable markers and the constitution requires an
  accessible name per interactive element; per-cell views give both for free. 200 cells is well within
  what MAUI handles in portrait.
- **Alternatives considered**: a single `GraphicsView` with manual hit-testing (rejected for v1 — fast,
  but screen-reader semantics and focus handling would have to be hand-built); `CollectionView` with a
  grid layout (rejected — virtualisation gets in the way at exactly 100 fixed cells).

## D6. MVVM with `CommunityToolkit.Mvvm`

- **Decision**: `[ObservableProperty]` and `[RelayCommand]` generated members; ViewModels hold display
  state only and forward intents to the engine.
- **Rationale**: named by the constitution as the source generator of record; hand-written
  `INotifyPropertyChanged` would be more code for the same result.
- **Alternatives considered**: hand-rolled base class (rejected — constitution's choice); ReactiveUI
  (rejected — far larger surface for a two-screen app).

## D7. Rotation and backgrounding without persistence

- **Decision**: the match lives in a DI-registered singleton engine service for the app's lifetime;
  views re-bind to it after a rotation. Nothing is written to storage (FR-027 as split).
- **Rationale**: FR-027 must survive rotation and brief backgrounding but explicitly not process
  termination; keeping state out of the view satisfies both without I/O.
- **Alternatives considered**: `Preferences`/file snapshots (rejected — that is the deferred v2
  feature); `IQueryAttributable` navigation payloads (rejected — state is larger than a route).

## D8. Test stack

- **Decision**: xUnit in `tests/Battleship.Engine.Tests`, plus ViewModel tests in the same project
  compiled against `net10.0` (no MAUI host); `dotnet test` is the gate.
- **Rationale**: Principle IV wants fast rule tests without a device; the engine and the ViewModels'
  turn/lock logic are both plain .NET.
- **Alternatives considered**: MSTest/NUnit (equivalent; xUnit's theory data fits the seed-replay and
  illegal-move tables); UI automation for rule checks (rejected — too slow, wrong layer).

## D9. Seed determinism as a first-class test

- **Decision**: a `SeedReplayTests` suite drives a full match from a recorded seed and shot sequence,
  asserting an identical final state and identical event stream on repeat.
- **Rationale**: Principle II states this as a test, not an aspiration; it is also the cheapest guard
  against someone reintroducing `Random.Shared`.
- **Alternatives considered**: asserting only final scores (rejected — misses ordering bugs in the
  event stream, which is what a future network layer would depend on).

## D10. Ship placement interaction: tap-to-select, tap-to-place, explicit rotate control

- **Decision**: the placement screen is a bottom fleet tray plus the 10x10 grid.
  1. Tap a ship chip to select it; a ghost preview appears at the last legal position.
  2. Tap a board cell to anchor the selected ship's origin there; its occupied cells are highlighted.
  3. `Rotate` toggles horizontal/vertical for the selected ship; tapping the selected chip again does
the same. Rotation is never gesture-only.
  4. Drag is an optional refinement: long-press a placed ship, then drag and release to re-anchor it.
  5. An illegal intent leaves the previous layout on screen and names the reason, reusing the engine's
`PlacementError` (FR-003, FR-024).
  6. `Randomise` refills only ships still missing; `Start` unlocks when `Missing` is empty.
- **Rationale**: on a 360x640 portrait screen, 10x10 leaves cells of roughly 32 logical pixels, so
drag-only placement is fiddly and impossible with a screen reader. Making tap the primary input and
rotating an explicit button keeps every placement action reachable without a gesture, which the
constitution's accessibility constraint requires. The engine never auto-rotates or auto-shifts: it
returns a reason, so the player always knows why a cell was refused.
- **Alternatives considered**: drag-and-drop only (rejected — inaccessible, error-prone at this cell
size); swipe-to-rotate (rejected — invisible gesture, and it conflicts with scrolling); auto-rotate
to fit on rejection (rejected — silent state change the player did not ask for); a modal per-ship
picker (rejected — extra taps for the common case).

## D11. Sequential placement with a pending ship (supersedes D10)

- **Decision**: placement is ordered and explicit. The screen takes the next unplaced ship
  automatically (Carrier → Battleship → Cruiser → Submarine → Destroyer), the player drops it on the
  board, manipulates it while it is *pending*, then confirms; confirming commits it and advances to
  the next ship.
  1. Drop: drag from the fleet list, or tap a board cell to drop the ship's origin there — the tap is
     the accessible equivalent of the drag.
  2. Move: tap another cell, or drag the pending ship.
  3. Rotate: the `Rotate` button, or tapping the pending ship again. Toggles around the current
     origin and never shifts the ship to make it fit.
  4. Confirm: commits the pending ship; the list advances. `Cancel` returns it to unplaced.
  5. An illegal move or rotation leaves the ship where it was and names the reason; Confirm stays
     disabled until the pending position is legal (FR-003, FR-024).
  6. `Randomise` fills every still-unplaced ship and skips the per-ship flow.
- **Rationale**: one ship at a time removes the ambiguity of "which ship does this tap edit", gives a
  real confirm/cancel pair (undo at ship granularity instead of cell granularity), and keeps the
  validation state in a single `PendingPlacement` the engine owns rather than a mutable board the UI
  edits. It also makes the rejection message obvious: the reason always belongs to the one pending ship.
- **Supersedes D10**, which committed on tap from a freely selectable tray. D10's accessibility
  finding survives: every action has a non-gesture path.
- **Alternatives considered**: commit-on-tap with a free ship choice (rejected — no cancel point, and
  a rejected tap does not say which ship was being moved); a mutable board the UI edits directly
  (rejected — splits validation between UI and engine, violating Principle I); per-ship modal dialog
  (rejected — extra taps, and modals complicate a screen reader flow on Android).

## D12. Placement controls: drag to move, Rotate and Confirm buttons (refines D11)

- **Decision**: the next ship arrives already placed at a default legal origin. The player moves it by
  drag/drop, rotates it with a `Rotate` button, and commits with a `Confirm` button that also places
  the following ship. A single tap on a cell moves the ship there as an accessible equivalent of the
  drag (TalkBack/VoiceOver consume drag gestures).
- **Rationale**: two explicit buttons are reachable by a screen reader and need no custom
  accessibility actions, which keeps T058 satisfied without extra platform code; drag stays for the
  common case. `Confirm` doubling as "next ship" removes a separate Advance control.
- **Refines D11**: D11's sequential pending model stands; only the control set changes (no drop step,
  no double-tap rotate).
- **Alternatives considered**: double-tap rotate (refused — TalkBack consumes the double tap as
  activate, so rotate would be unreachable); `AccessibilityAction`/`UIAccessibilityCustomAction` per
  cell (works, but more platform code than one visible button).
- **No-legal-origin fallback**: if no legal position exists for the next ship, `Begin` returns the
  pending placement with `OutOfBounds` and the screen offers `Reset` (empty the draft, restart from
  the Carrier) or `Randomise`. The draft is never cleared automatically — losing the player's work
  without consent would be worse than the error. Reaching this state is effectively impossible with
  17 occupied cells on a 100-cell board, so it is a defensive branch, not a designed flow.

## Open questions

None. No item in the Technical Context remains marked `NEEDS CLARIFICATION`.
