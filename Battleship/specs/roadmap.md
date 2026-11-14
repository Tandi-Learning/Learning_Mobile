# Roadmap – Deferred Features

**Purpose**: One place to record work that has been consciously pushed out of a release, so it is
not lost when a spec is trimmed. Nothing here is implemented or planned yet; an item becomes real
only when it is turned into a feature spec with `/speckit.specify` (which will get its own number
and directory under `specs/`).

**Status legend**: *Deferred* = decided out of the current release, not scheduled · *Candidate* =
plausible next step, not decided · *Not scheduled* = deliberately out of scope with no target.

## v2

| Item | Origin | Notes |
|---|---|---|
| Resume an interrupted match after process termination | FR-027 (split 2026-11-12), Clarifications Session 2026-11-10 | v1 keeps rotation/backgrounding survival in memory only; see sketch below |
| Difficulty selection, or an adaptive/stronger AI | FR-014, Clarifications Session 2026-11-10, Assumptions | v1 ships one fixed difficulty (random legal targeting + adjacent follow-up) |

### Resume after process termination (v2)

Moved out of v1 on 2026-11-12. Behaviour to restore:

- The in-progress match is written to local storage after each resolved shot.
- On next launch the stored match is offered for resumption, with both boards, the shot history and
  the current turn intact.
- Declining the offer discards the stored match and leaves the session tally unchanged.
- Unreadable match data — corrupt, or written by an incompatible version — starts a fresh match
  rather than crashing.
- Abandoning a match (FR-032) must also delete its stored copy.

Added cost v1 avoided: a versioned schema, migration and corruption handling, storage-failure
handling, and the interaction between stored state and the session tally.

Rationale for deferring: a match is targeted at under 5 minutes (SC-002), so process-termination
resume is rarely reached, while it is the only item in v1 that needs device storage.

### Difficulty levels (v2)

v1 has no difficulty selector. Candidate shapes: a fixed set of levels (easy/normal/hard), or a
single adaptive opponent that tracks hit patterns. Either one changes FR-014, SC-005's scripted
match matrix, and the Assumptions note about AI simplicity.

## v3

| Item | Origin | Notes |
|---|---|---|
| Online two-player multiplayer | Future Scope section of `001-battleship-game`, FR-030 and FR-031, plan AC-1 to AC-3 | Deferred but constraining: rules must stay outside the UI and independent of in-process fleet state. Will need its own spec |
| Hot-seat (two humans, one device) | Assumptions | Not included in v1 |

## Not scheduled

- Rule variants: salvo mode, aircraft, moving submarines, non-10x10 boards (Assumptions).
- Tablet-optimised layouts, desktop and web targets (Assumptions).
- Localisation / additional locales (Assumptions).
- Accounts, cloud sync, analytics (FR-031 keeps v1 offline and account-free).

## Resolved decisions

- **2026-11-12 — architecture constraints moved to the plan.** `FR-028` to `FR-030` are out of
  `spec.md` and recorded in `001-battleship-game/plan.md` as AC-1 to AC-3. The spec keeps only the
  observable consequence (FR-030, "a match's outcome must not depend on both fleets being held in
  one process") and FR-031. FR-028 and FR-029 are vacant by design and are not reused.
- **2026-11-12 — resume deferred to v2.** `FR-027` was split; v1 keeps rotation and backgrounding
  survival in memory only.
