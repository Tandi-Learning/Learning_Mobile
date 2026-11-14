# Implementation Plan: Battleship – Single Player vs. AI

**Branch**: `001-battleship-game` | **Date**: 2026-11-12 | **Spec**: [spec.md](./spec.md)

**Input**: Feature specification from `specs/001-battleship-game/spec.md`

**Status**: Phases 0 and 1 complete, regenerated 2026-11-13 after the placement redesign
(research D11/D12, FR-022/FR-023): the engine gains a `Placement` namespace and a pending-placement
model. Constitution Check and its post-design re-check both PASS; `tasks.md` is produced by
`/speckit.tasks`, not this command.

## Summary

One local player plays a classic 10x10 Battleship match against a simple AI: place ships one at a
time (next ship pre-placed, drag to move, `Rotate`/`Confirm` buttons) or randomise the whole fleet,
exchange single alternating shots, see turn ownership, fleet rosters and shot outcomes, then rematch
with a session tally. Everything is offline, portrait, phone-sized, and
colour-independent.

Technical approach: a plain `net10.0` rules library owns the board, fleet validation, shot
resolution, turn order and win condition, with all randomness injected through a seedable source.
A MAUI MVVM app on top of it translates engine state into display state; an `IOpponent` abstraction
lets the simple AI take turns through the same entry point a remote player would later use.

## Technical Context

**Language/Version**: C# 14 / .NET 10 (SDK 10.0.401). Engine and tests target `net10.0`; app targets
`net10.0-android`, `net10.0-ios`, and `net10.0-maccatalyst` (Windows TFM optional, desktop is out of
scope per Assumptions).

**Primary Dependencies**: `CommunityToolkit.Mvvm` (observable properties/commands — named by the
constitution as the source generator of record; hand-written `INotifyPropertyChanged` is more code
and more error-prone), `xUnit` + `dotnet test` (replaces a bespoke harness and runs headless on CI),
`System.Text.Json` (in-box, no package, required by Principle III for state round-tripping).

**Storage**: None in v1. Match state lives in memory; nothing is written to device storage (FR-027
as split). No database, no files, no preferences beyond platform-restored app state.

**Testing**: xUnit for the engine (pure rule and seed-determinism tests, no device); ViewModel tests
for turn/input-lock display state; device-level checks limited to layout and gestures.

**Target Platform**: Android and iOS phones, portrait, 360x640 logical pixels (SC-006). Engine also
runs on the desktop CLI.

**Project Type**: mobile-app plus two class libraries (MAUI shell, headless ViewModels, UI-independent engine).

**Performance Goals**: Shot outcome reflected on screen within 300 ms of the tap; AI reply revealed
after a 0.5–1 s deliberate pause and completed within 1 s (SC-004). A full match under 5 minutes
(SC-002).

**Constraints**: Offline only, no account, no telemetry (FR-031); no persistence across process
termination (v2, see `specs/roadmap.md`); playable one-handed in portrait; hit, miss and sunk states
distinguishable without colour (FR-033); warnings as errors in authored code, nullable and implicit
usings enabled.

**Scale/Scope**: Two 10x10 boards, five ships per side, four user stories, 24 acceptance scenarios,
32 functional requirements. Screens: home (launch: new match, session record — FR-034), placement,
match, result. No variants, no localisation, no
multiplayer.

## Architecture Constraints

Carried out of the spec on 2026-11-12 (formerly FR-028 to FR-030) because they are design decisions
rather than user-observable requirements. The spec keeps only the observable consequence, now
**FR-030**. These constraints are gated by Principle III and are what the tasks phase must trace to.

| ID | Constraint | Origin | Where it lands |
|----|------------|--------|----------------|
| AC-1 | All game rules are evaluated in one rules component that is independent of the user interface, so the same logic can later run authoritatively on a server or be reused for a remote opponent. | was FR-028 | `src/Battleship.Engine` — the only place hit computation, fleet validation and win detection exist. No MAUI or platform reference. |
| AC-2 | Game state is fully described by serializable data (boards, ships, shots, turn, result) and is reconstructable from that data alone. | was FR-029 | `Battleship.Engine.Serialization` via `System.Text.Json`; round-trip equality is a test, not a convention. |
| AC-3 | The AI opponent consumes the same interface as a human turn-taking opponent, so it can later be replaced by a remote player without changing the rules or UI. | was FR-030 | `IOpponent` implemented by `AiOpponent`; the engine exposes one turn entry point used by UI gestures, the AI and any future remote opponent. |

FR-028 and FR-029 are now vacant in `spec.md` by design: the numbers are not reused, so any old
citation is visibly stale rather than silently pointing at a different requirement.

## Constitution Check

*GATE: must pass before Phase 0 research. Re-check after Phase 1 design.*

| Principle | Verdict | How this plan satisfies it |
|-----------|---------|----------------------------|
| **I. Rules Engine Is UI-Independent (NON-NEGOTIABLE)** | PASS | Engine is a separate `net10.0` library with no MAUI/platform reference, buildable and testable from the desktop CLI. ViewModels forward intents and map state to display; no hit computation, fleet validation or occupancy checks in VMs or XAML. |
| **II. Deterministic and Verifiable Rules** | PASS | `IRandomSource` with an injectable seed covers fleet placement and AI shot choice; rule code reads no ambient RNG, no `DateTime.Now`, no `Guid.NewGuid()`, no static mutable state. Seed-replay determinism is a test. Each rule carries an allowed-path and rejected-path test. |
| **III. Multiplayer-Ready by Construction** | PASS | One turn entry point (`apply shooting intent → events`) shared by UI, AI and future remote opponent (AC-1, AC-3); lossless `System.Text.Json` round-trip verified by test (AC-2); opponent behind `IOpponent`. No network or persistence code added in v1. |
| **IV. Test-First for Game Rules** | PASS | Engine tests are written before engine code in the tasks phase, red then green; ViewModel turn/input-lock logic is testable without a UI host; device automation is reserved for layout and gestures only. |
| **V. Ship the Smallest Playable Increment** | PASS | No persistence, network, accounts, analytics, animation library or variant rules. Two dependencies exist and each is justified above; abstractions (`IOpponent`, `IRandomSource`) are introduced at their first real use, not speculatively. |

**Gate result: PASS — no violations, so no Complexity Tracking entries are required.**

Note on the spec change that produced this section: moving AC-1 to AC-3 out of the requirements
strengthens Principle V compliance (the spec no longer constrains internal structure) and does not
weaken Principle III, which the plan now carries explicitly.

### Post-design re-check (after Phase 1)

| Principle | Verdict | Evidence from the design artifacts |
|-----------|---------|------------------------------------|
| **I. Rules Engine Is UI-Independent** | PASS | [engine-api.md](./contracts/engine-api.md) exposes only plain records (`GameState`, `Coordinate`, `Shot`, `OpponentView`, `GameEvent`) — no MAUI or platform type crosses the boundary, and the contract is synchronous, so even the AI pause stays in the ViewModel. |
| **II. Deterministic and Verifiable Rules** | PASS | `GameState.Seed` and `IRandomSource.Seeded` are the only randomness (research D2); [data-model.md](./data-model.md) gives `Shot` a `Sequence` instead of a timestamp, so no clock or `Guid` enters state. Seed-replay is a named test (D9, quickstart V6). |
| **III. Multiplayer-Ready by Construction** | PASS | One entry point, `ITurnEngine.ApplyShot`, used by the UI and by `ApplyOpponentTurn` for the AI; `IOpponent` + `OpponentView` is the only opponent surface (AC-3); the payload is versioned and lossless with a published schema (AC-2). |
| **IV. Test-First for Game Rules** | PASS | The contract specifies postconditions per method, so rule tests are writable before implementation; quickstart V6 defines the determinism and round-trip tests. Ordering of test-before-code is enforced in the tasks phase. |
| **V. Ship the Smallest Playable Increment** | PASS | No dependency beyond the two justified in Technical Context; `schemaVersion` is one property justified by AC-2 and the v2 resume item. Source-generated JSON contexts were considered and deferred (D3). |
| **Design change since the gate** | — | None. The Constitution Check result is unchanged: **PASS**, Complexity Tracking still empty. |

## Project Structure

### Documentation (this feature)

```text
specs/001-battleship-game/
├── plan.md              # This file
├── spec.md              # Feature specification
├── checklists/
│   └── requirements.md  # Spec quality checklist (16/16 after this change)
├── research.md          # Phase 0 output — decisions D1..D9, no open unknowns
├── data-model.md        # Phase 1 output — entities, invariants, transitions, FR trace
├── quickstart.md        # Phase 1 output — validation scenarios V1..V6
├── contracts/
│   ├── engine-api.md    # Phase 1 output — public engine surface (AC-1, AC-3)
│   └── state-schema.json # Phase 1 output — serialized state, schemaVersion 1 (AC-2)
└── tasks.md             # /speckit.tasks output, not created here
```

### Source Code (repository root)

```text
src/
├── Battleship.Engine/            # net10.0, no MAUI reference (Principle I)
│   ├── Model/                    # Game, Board, Ship, Shot, Coordinate, ShipType
│   ├── Rules/                    # fleet validation, shot resolution, win condition
│   ├── Turn/                     # turn engine: the single entry point (AC-1, AC-3)
│   ├── Opponents/                # IOpponent, AiOpponent
│   ├── Placement/                 # Progress on the fleet: PendingPlacement, Begin/Confirm/Clear (FR-022)
│   ├── Random/                   # IRandomSource, seeded implementation (Principle II)
│   └── Serialization/            # System.Text.Json state round-trip (AC-2)
├── Battleship.ViewModels/        # net10.0 — session, display state, commands (no rules)
└── Battleship.App/               # MAUI: Views (XAML), board controls, DI host

tests/
└── Battleship.Engine.Tests/      # net10.0, xUnit — rules, determinism, serialization, ViewModels
```

**Structure Decision**: Four projects, not one. The engine split is forced by Principle I: it must
target plain `net10.0` while the app needs platform target frameworks, and a MAUI project cannot be
built or tested headless. The test project is forced by "no device, emulator or UI dependency".
`Battleship.ViewModels` was added during task generation: Principle IV requires ViewModel display
logic to be testable without a UI host, and a `net10.0` test project cannot reference a
platform-TFM app project. It holds session state and commands only — no rule logic. Nothing else is
separated: no per-feature folders inside the engine, and no interface project.

## Complexity Tracking

No violations to justify. The three-project layout is required by Principle I rather than chosen for
convenience, so it is not recorded as complexity.
