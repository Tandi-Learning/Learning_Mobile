<!--
Sync Impact Report
==================
Version change: unratified template (0.0.0) -> 1.0.0 (initial ratification)
Bump rationale: first adoption; no prior governed practice to break, so MINOR/MAJOR
  semantics do not apply yet. Baseline established at 1.0.0.

Modified principles:
  [PRINCIPLE_1_NAME] -> I. Rules Engine Is UI-Independent (NON-NEGOTIABLE)
  [PRINCIPLE_2_NAME] -> II. Deterministic and Verifiable Rules
  [PRINCIPLE_3_NAME] -> III. Multiplayer-Ready by Construction
  [PRINCIPLE_4_NAME] -> IV. Test-First for Game Rules
  [PRINCIPLE_5_NAME] -> V. Ship the Smallest Playable Increment

Added sections:
  [SECTION_2_NAME] -> Technology and Platform Constraints
  [SECTION_3_NAME] -> Development Workflow

Removed sections: none

Follow-up TODOs: none. No placeholders deferred.
  (Review note: Principle IV is the most demanding gate and "warnings as errors in code
  we author" may need to exclude MAUI XAML-generated code. Both are deliberate, reversible
  choices recorded here for the next amendment, not open TODOs.)

This report is scratch material for amendment review and must be deleted before commit.
-->

# Battleship Constitution

A .NET MAUI Battleship game. v1 is a single player match against a simple AI; online
multiplayer between two mobile apps is planned. Every principle below exists to keep that
second phase an addition rather than a rewrite.

## Core Principles

### I. Rules Engine Is UI-Independent (NON-NEGOTIABLE)

All game rules live in a plain .NET class library that references no MAUI, platform, or
presentation assembly. The engine owns the board, fleet composition, shot resolution,
turn order, and win conditions; it exposes them through a small, documented public API.

- The library MUST target `net10.0` (no `-android`, `-ios`, `-maccatalyst`, or `-windows`
  target framework) and MUST build and run on the desktop CLI without a device or emulator.
- ViewModels and XAML MUST NOT contain rule logic: no hit computation, no fleet
  validation, no "is this cell occupied" checks. They translate engine state into
  display state and forward intents.
- A rule that cannot be exercised without launching the app is in the wrong layer.

**Rationale**: the rules are the only part of this game that must survive the move to
multiplayer, and they are the only part that can be verified cheaply. Coupling them to MAUI
makes them untestable on CI and unshareable with a future server.

### II. Deterministic and Verifiable Rules

The engine MUST be a pure function of its inputs. Randomness (fleet placement, AI shot
selection) is injected through an abstraction with a seed, never read from an ambient
global generator. No `DateTime.Now`, no `Guid.NewGuid()`, no static mutable state inside
rule evaluation.

- Any two runs with the same seed and the same sequence of shots MUST produce identical
  state. This is a test, not an aspiration.
- Every functional requirement that constrains play MUST have at least one automated test
  asserting the allowed and the rejected path (e.g. overlapping placement is refused,
  firing twice at one cell is refused, the last sunk ship ends the match).

**Rationale**: a battleship engine is a small state machine with many boundary rules; seeded
determinism turns "it usually works" into a reproducible test suite, and it is what makes
network desync debuggable later.

### III. Multiplayer-Ready by Construction

Game state MUST be serializable and transport-agnostic from day one, even though v1 has no
network code.

- The engine exposes a single turn-based entry point (apply a shooting intent, return the
  resulting events) used identically by the local AI, a UI gesture, and — later — a remote
  opponent. No path may bypass it.
- State MUST round-trip through a serialization format without loss, verified by test.
- Opponent behaviour is chosen behind an interface. The AI is one implementation; a remote
  human is a future second one, not a parallel code path.
- No network, account, or persistence dependency is added until the multiplayer feature is
  specified. Being ready for multiplayer is a structural property, not shipped code.

**Rationale**: "we'll add multiplayer later" fails when state lives in view code and turns
are implicit. Structural readiness costs almost nothing now and is expensive to retrofit.

### IV. Test-First for Game Rules

Tests for engine behaviour are written before the implementing code and MUST be seen to
fail for the right reason before they pass (red → green → refactor). No engine behaviour is
merged without a covering test.

- Rule tests are fast unit tests with no device, emulator, or UI dependency.
- ViewModel logic that encodes presentation state (whose turn it is shown, input enabled or
  locked) MUST be testable without a UI host.
- UI automation is limited to what only a device can prove (layout, gestures); it is not a
  substitute for rule tests.
- A failing or skipped test is never resolved by weakening the assertion. If a rule must
  change, the spec changes first.

**Rationale**: the spec's success criteria are behavioural, so the cheapest honest evidence
is an executable rule suite. Test-first also forces the UI-independence required by
Principle I.

### V. Ship the Smallest Playable Increment

Implement only what the current spec requires. v1 is a complete single-player match against
a simple AI, played offline, in portrait on a phone.

- Deferred by decision, not by accident: multiplayer, accounts, persistent statistics,
  difficulty progression, animations beyond functional feedback, localization, and
  additional board or fleet variants. They stay out of code until specified.
- New dependencies require a one-line justification in the plan: what it replaces and why
  hand-written code is worse. A dependency that only saves typing is rejected.
- Abstractions are introduced at the second real use, not in anticipation of a third.
- Prefer the platform's built-in capability over a package; prefer a package over custom
  infrastructure.

**Rationale**: the project is a learning exercise in specification-driven development; scope
discipline is the thing being practiced, and every speculative layer obscures whether the
spec actually drove the code.

## Technology and Platform Constraints

- **Runtime**: .NET 10 (`net10.0`). MAUI target frameworks are `net10.0-android`,
  `net10.0-ios`, `net10.0-maccatalyst`, and `net10.0-windows10.0.19041.0`. The rules library
  targets plain `net10.0`. SDK-style projects, nullable reference types enabled, implicit
  usings enabled, warnings treated as errors in code we author.
- **UI pattern**: MVVM. Views are XAML; bindings are compiled where the toolkit allows;
  `CommunityToolkit.Mvvm` is the source generator of record for observable properties and
  commands. No business state in code-behind.
- **Offline-first**: v1 performs no network calls at runtime. No telemetry, analytics, or
  crash-reporting SDK ships in v1.
- **Data**: v1 persists nothing across launches beyond what the platform requires to restore
  a paused app. Session-only statistics are held in memory. Serialization uses
  `System.Text.Json` so the format is inspectable and version-tolerant.
- **Security hygiene**: no credentials, tokens, keystores, or API keys in source control.
  Build and signing configuration stays outside the repository.
- **Accessibility and layout**: every interactive element has an accessible name; the game
  is playable one-handed in portrait on a 360×640 logical-pixel screen; hit, miss, and sunk
  cells are distinguishable without relying on colour alone.

## Development Workflow

The project follows the Spec Kit cycle, and no phase is skipped:

1. **Constitution** — this document, maintained by `/speckit-constitution`. Amended only
   through the governance rules below.
2. **Specify** — `/speckit-specify`: behaviour and success criteria, technology-agnostic.
   Review gate before planning.
3. **Clarify** — `/speckit-clarify`: every `[NEEDS CLARIFICATION]` marker resolved or
   explicitly deferred in Assumptions.
4. **Plan** — `/speckit-plan`: architecture and file layout, including a Constitution Check
   section that names each principle and how the plan satisfies it. Review gate before task
   generation.
5. **Tasks** — `/speckit-tasks`: ordered, independently verifiable work items traced to
   requirements.
6. **Analyze** — `/speckit-analyze`: cross-artifact consistency check (spec ↔ plan ↔ tasks)
   before code.
7. **Implement** — `/speckit-implement`: tasks executed in order; each user story remains
   independently shippable.

Quality gates for any change:

- `dotnet build` succeeds for the rules library and the MAUI targets being touched.
- `dotnet test` passes for the rules library; new engine behaviour arrives with its test.
- No new build warning in authored code. No commented-out code and no debug output left in
  committed source.
- The change is traceable to a requirement or task. Work with no spec justification is
  either added to the spec first or dropped.
- Feature work happens on a feature branch created by the Spec Kit workflow; `master` stays
  in a state that builds and tests clean.

## Governance

This constitution supersedes ad-hoc practice and individual preference. Where it conflicts
with a plan, a task, or a pull request, the constitution wins and the other artifact is
corrected.

- **Amendments** require a written rationale (what practice failed and what replaces it), an
  update to this file, and a version bump under semantic versioning: MAJOR for a removed or
  redefined principle, MINOR for a new principle or materially expanded obligation, PATCH
  for clarification with no change in obligation.
- **Compliance** is checked at every plan review and every code review. A violation must be
  either fixed or recorded as an explicit, time-bounded exception in the plan's Complexity
  Tracking table with the simpler alternative that was rejected and why.
- **Complexity is a cost**: any deviation from Principle V must be justified against a
  concrete current requirement, never a hypothetical future one.
- **Propagation**: amendments require re-checking the active spec, plan, and tasks for
  contradictions; the amendment is not complete until they agree.

**Version**: 1.0.0 | **Ratified**: 2026-11-10 | **Last Amended**: 2026-11-10
