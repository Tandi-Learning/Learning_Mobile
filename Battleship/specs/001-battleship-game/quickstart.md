# Quickstart: validating Battleship – Single Player vs. AI

**Feature**: `001-battleship-game` | **Date**: 2026-11-12

Validation guide for the feature once `/speckit.tasks` has created the projects. It proves the
behaviour in [spec.md](./spec.md) against the design in [plan.md](./plan.md),
[data-model.md](./data-model.md) and [contracts/engine-api.md](./contracts/engine-api.md). It contains
no implementation code: build and test commands only.

## Prerequisites

- .NET SDK 10.0.401 (already installed)
- MAUI workloads: `android`, `ios` or `maccatalyst` (already installed)
- An Android emulator or a physical device for the UI checks; the engine checks need neither

## Setup

```bash
# from the repository root
dotnet restore
dotnet build src/Battleship.Engine/Battleship.Engine.csproj
dotnet test tests/Battleship.Engine.Tests/Battleship.Engine.Tests.csproj
```

Expected: the engine builds for `net10.0` with no warnings, and the rule suite passes. The engine
must build and test **without** a device, emulator or MAUI workload (Principle I).

## Run

```bash
# Android
dotnet build src/Battleship.App/Battleship.App.csproj -f net10.0-android -t:Run
```

Expected: the app opens in portrait with a fleet on both boards and the player to move.

## Validation scenarios

Each scenario maps to a user story and the requirement IDs it proves. Run them in order; the later
ones assume a working match.

### V1 — Play a complete match (US1, FR-001 to FR-010, FR-019, FR-021)

1. Start a match with the fleet pre-placed. Tap an un-fired enemy cell.
2. Expected: the cell reveals miss or hit, the status line names the outcome, and the AI replies after
   a visible pause (roughly 0.5–1 s, no longer than 1 s).
3. Keep firing until the enemy fleet is sunk. Expected: victory is shown immediately on the last shot,
   the final ship is named as sunk **before** the result appears, and further taps do nothing.
4. Repeat to a defeat. Expected: defeat is shown on the AI's last shot and no further shots land.

### V2 — Legal placement only (US2, FR-002, FR-003, FR-022, FR-023, FR-024)

1. Enter manual placement. Expected: the `Carrier` is offered as the pending ship, and the fleet list shows the other four as not yet placed.
2. Drag the already-placed carrier to the right edge so it would extend off the board, then tap `Confirm`.
3. Expected: the reason names the bounds problem, `Confirm` is disabled, and the ship stays where it was.
4. Tap `Rotate`, then `Confirm`. Expected: the carrier lies vertically at the same origin, is committed, and the `Battleship` appears pre-placed as the new pending ship.
5. Move the pending battleship onto a cell occupied by the confirmed carrier.
6. Expected: overlap rejected, position unchanged, `Confirm` disabled.
7. Cancel the pending ship. Expected: it returns to unplaced and is offered again as pending.
8. Place four ships. Expected: start is disabled and the app says one ship remains; the fifth is pending.
9. `Confirm` the fifth. Expected: start enabled.
10. `Randomise` from a fresh placement. Expected: all five placed legally in one step, start enabled.
11. Turn on a screen reader and repeat steps 1, 4 and 9 without any drag gesture. Expected: drop, rotate and confirm are all reachable.

### V3 — Readable game state (US3, FR-017, FR-018, FR-020, FR-033)

1. Look at the opponent board. Expected: only fired cells are marked; un-hit ships are invisible.
2. While the AI resolves, tap the opponent board. Expected: input is ignored, no turn consumed.
3. Check the rosters. Expected: sunk ships are distinguishable from afloat ones.
4. View the markers in a greyscale or colour-blind simulation. Expected: miss, hit and sunk are still
   distinguishable by shape alone.

### V4 — Match lifecycle (US4, FR-025, FR-026, FR-032)

1. Finish a match and choose rematch. Expected: both boards cleared, fresh fleets, tally unchanged
   until the new match completes.
2. Start a match and abandon it. Expected: return to the home screen, no tally change, no resumption.
3. Complete two matches. Expected: the home screen shows wins, losses and matches played for this
   session.

### V5 — Continuity without persistence (FR-027 as split)

1. Rotate the device mid-match. Expected: boards, shots and the current turn are unchanged.
2. Background the app briefly and return. Expected: match intact, still the same turn.
3. Force-stop the app and reopen. Expected: **no** resume offer — a new match starts. This is the v2
   boundary; see [../roadmap.md](../roadmap.md).

### V6 — Determinism and state round-trip (Principle II, AC-2)

```bash
dotnet test --filter "FullyQualifiedName~SeedReplay|FullyQualifiedName~Serialization"
```

Expected: replaying a recorded seed and shot sequence reproduces an identical state and event stream;
serializing and deserializing a mid-match state returns an equal state, validated against
[contracts/state-schema.json](./contracts/state-schema.json).

## Success criteria check

| Criterion | How to verify |
|---|---|
| SC-001 | First shot within 60 s of launch, using default placement only |
| SC-002 | A full match completes under 5 minutes |
| SC-003 | Every illegal action in V2/V3 changes nothing and consumes no turn |
| SC-004 | Shot feedback within 300 ms; AI reply within 1 s |
| SC-005 | 20 scripted matches (device or engine-level) produce the correct result every time |
| SC-006 | Both boards, rosters and turn visible on a 360x640 portrait screen with no scrolling |
| SC-007 | V5 steps 1–2 never lose a turn, a shot or a placed ship |
| SC-008 | Point at three arbitrary cells and ask a first-time player to name them from the labels alone (columns A–J, rows 1–10); no instructions or guessing |

## Not covered here

Multiplayer, difficulty selection and resume-after-termination are out of scope for v1 and are tracked
in [../roadmap.md](../roadmap.md).
