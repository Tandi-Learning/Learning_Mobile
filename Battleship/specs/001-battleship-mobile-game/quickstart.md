# Quickstart: Validating the Battleship Mobile Game

A run guide, not an implementation guide. Details live in [plan.md](./plan.md),
[data-model.md](./data-model.md) and [contracts/game-engine.md](./contracts/game-engine.md).

## Prerequisites

- .NET 10 SDK (`dotnet --version` → 10.0.x).
- MAUI workloads for the targets you build: `dotnet workload install maui` (or `maui-android`,
  `maui-ios`, `maui-windows`).
- A device or emulator for the manual runs; Windows or Mac Catalyst is the fastest loop.

## Automated checks

```bash
# From the repository root
dotnet test tests/Battleship.Tests/Battleship.Tests.csproj
dotnet build Battleship.csproj -f net10.0-windows10.0.19041.0
```

Expected: all tests pass, build succeeds with zero new warnings.

| Test class | Proves |
|---|---|
| `FleetPlacerTests` | lengths 5/4/3/3/2, horizontal/vertical placement, overlap and edge rejection with the reason reported, refused rotation and refused move leaving the board intact, random layouts always valid and re-randomizable, `IsComplete` false until all five ships are placed (FR-002–FR-006) |
| `GameEngineTests` | one shot per cell, hit/miss/sunk outcomes, sunk names the ship, fleet loss ends the match exactly once, no extra shot on hit, player fires first, `CreateMatch` rejects an incomplete fleet, concealment of un-hit enemy cells (FR-001, FR-007–FR-011, FR-020) |
| `NormalTargetSelectorTests` | every untargeted cell reachable, never re-targets, ignores hit adjacency (FR-014) |
| `HardTargetSelectorTests` | adjacency after a hit, line extension, parity search when no unresolved hit, isolated cells skipped, ≤65 shots average over 20 seeded layouts (FR-014, SC-007) |
| `StatsCalculatorTests` | empty records render zeros and "—", win rate, average and fewest shots from wins only, abandoned matches absent (FR-018, US4) |
| `MatchRepositoryTests` | snapshot round-trip, single row enforced, schema-version mismatch reported as "nothing to resume", records append-only (FR-015, FR-017) |

## Run the app

```bash
dotnet build Battleship.csproj -t:Run -f net10.0-windows10.0.19041.0
```

(or launch the Android emulator / device from your IDE). The app opens on the home screen with no
resume offer on a clean install.

## Manual validation runs

| # | Steps | Expected | Requirement |
|---|---|---|---|
| 1 | Launch, pick Normal (Hard once US2 exists), confirm a random fleet, fire once | First shot reachable in under 60 s without instructions; valid layout accepted | SC-001, FR-005, FR-006 |
| 2 | Tap the same enemy cell twice, then tap rapidly during the computer's turn | Second tap rejected with visible feedback; no state change; "Computer is thinking" visible | FR-020, FR-025 |
| 3 | Sink one ship | The named ship is announced and its whole length marked | FR-010 |
| 4 | Play to a win, note shots taken | Winner screen with rematch and home; Hard demonstrably fires next to its hits | FR-011, FR-012, FR-014 |
| 5 | Start a match, fire two shots, force-quit, relaunch, choose resume | Same boards, marks, turn and difficulty | FR-015, FR-016, SC-005 |
| 6 | Start a match, abandon it after confirming | No resume offer; the abandoned match does not appear in the record | FR-017, US4 scenario 3 |
| 7 | On the enemy grid before any shot lands | No ship is visible; only your own fleet is shown | FR-001 |
| 8 | Enable a screen reader and play a full match | Every cell announces its coordinate and result; hit, miss and sunk are spoken | FR-021, SC-004 |
| 9 | Rotate the device mid-placement and mid-turn; set the largest system font | Placement progress preserved, no clipping, every control reachable | FR-024, SC-006 |
| 10 | Turn sound and haptics off, restart the app | Settings persist; visual and screen-reader feedback unchanged | FR-023 |
| 11 | Enable airplane mode and play a full match | Everything works; no network call | FR-019 |
| 12 | Open the record screen with no completed matches, then after one win and one loss | Zeros and an encouragement first, then exact counters and averages | FR-018, US4 |
| 13 | On Hard, play several matches | The opponent averages well under the ~95 shots untargeted play needs | SC-007 |
| 14 | On a mid-range phone, time 100 consecutive shots with a stopwatch and count any result that appears later than 1 s after the tap | At least 95 of the 100 results pass | SC-003, FR-025 |

## Failure signals to watch

- A saved match from an older build loads half-initialised instead of being refused → schema version
  check missing.
- Enemy ships visible at any point before being hit → FR-001 concealment broken.
- A hit grants another player shot, or the computer fires twice → FR-009/FR-008 broken.
- Board cells unreachable or clipped after rotation or at the largest font size → FR-024 regression.
- Tests that depend on `DateTime.Now`, a real device database or an unseeded `Random` → Principle II
  violation; inject the value instead.
