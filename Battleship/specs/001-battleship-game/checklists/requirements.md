# Specification Quality Checklist: Battleship – Single Player vs. AI

**Purpose**: Validate specification completeness and quality before proceeding to planning
**Created**: 2026-11-11
**Feature**: [spec.md](../spec.md)

> Validation iteration 4. Iterations 1 (13/16), 2 (14/16) and 3 (14/16) are superseded.
> Changes since iteration 3: FR-028 to FR-030 removed from the spec and carried into
> [plan.md](../plan.md) as architecture constraints AC-1 to AC-3.

## Content Quality

- [x] No implementation details (languages, frameworks, APIs)
- [x] Focused on user value and business needs
- [x] Written for non-technical stakeholders
- [x] All mandatory sections completed

## Requirement Completeness

- [x] No [NEEDS CLARIFICATION] markers remain
- [x] Requirements are testable and unambiguous
- [x] Success criteria are measurable
- [x] Success criteria are technology-agnostic (no implementation details)
- [x] All acceptance scenarios are defined
- [x] Edge cases are identified
- [x] Scope is clearly bounded
- [x] Dependencies and assumptions identified

## Feature Readiness

- [x] All functional requirements have clear acceptance criteria
- [x] User scenarios cover primary flows
- [x] Feature meets measurable outcomes defined in Success Criteria
- [x] No implementation details leak into specification

## Notes

**Iteration 4: 16 of 16 items pass.** Both previously open items were consequences of Finding 1,
which is now resolved.

**Iteration 5 (minor): still 16 of 16.** The `## Assumptions` bullet no longer names `.NET MAUI`, so
the two "no implementation details" items now pass on the spec's own text rather than by treating a
platform note as an acceptable exception. The framework lives in `plan.md` Technical Context.
`**Input**` still quotes the original request verbatim, which is intended.

**Iteration 6 (minor): still 16 of 16.** Added **FR-034** (launch home screen: start a new match,
session record once one exists, no quit action) and **US4 scenario 5** covering it, so the new
requirement arrives with its scenario in the same change. An Assumptions bullet records that the
home screen is the future entry point for additional modes (online multiplayer, v3), which is why it
must stay valid with no match in progress. Requirement count is now 32; scenario count 24.

**Iteration 7 (minor): still 16 of 16.** Added **SC-008** — a player can name any target cell from
the board labels alone (columns A–J, rows 1–10), demonstrated by naming three cells on request. It
measures the user-facing purpose of FR-001 and row numbering stays 1–10 as specified. No new FR was
needed: FR-001 already defines both axes. SC-008 is traced in `tasks.md` T032 (board headers) and in
the `quickstart.md` success-criteria table.

**Iteration 8 (minor): still 16 of 16.** `FR-022` reworded from "each ship can be dragged and
rotated" to the sequential model now designed (one ship at a time in fleet order: dropped,
repositioned, rotated while pending, then confirmed, with cancel). Still testable through US2
scenario 1 plus the pending/confirm rules in `contracts/engine-api.md`. The interaction decision is
recorded as research **D11**, which supersedes D10; `data-model.md` gained `PendingPlacement` and
`quickstart.md` V2 now walks the drop → move → rotate → confirm flow.

**Iteration 9 (minor): still 16 of 16.** `FR-023` and US2 scenario 6 clarified so the random layout
is available *before* the first ship is placed as well as during placement, letting a player skip
manual placement entirely. No new requirement: the randomise alternative already existed, its
availability window is now explicit.

### What changed in iteration 4

- Removed the three architecture requirements from `## Requirements`. They were design decisions
  ("a single rules component", "fully serializable state", "the AI consumes the same interface as a
  human opponent"), not verifiable user outcomes.
- They are now `AC-1`, `AC-2` and `AC-3` in [plan.md](../plan.md), with their origin, the component
  that satisfies each, and the constitution principle that gates them.
- The spec keeps the one observable consequence as **FR-030** ("the outcome of a match must not
  depend on both fleets being held in one process") and **FR-031** ("no network connection or user
  account in v1"). Both numbers were left unchanged so existing citations stay valid.
- **FR-028 and FR-029 are now vacant, deliberately.** They are not reused, so anything still citing
  them is visibly stale instead of quietly pointing at a different requirement. A parenthetical in
  the Requirements section records the move.
- The `## Assumptions` bullet about multiplayer now states that the internal structure satisfying
  FR-030 is a plan-level decision.

### Functional requirement coverage after the change

32 requirements remain (FR-001 to FR-027, FR-030 to FR-034). Every user-visible requirement has a
Given/When/Then scenario; the two that are verified differently are:

- **FR-030** — a property of the design, proved by the engine test that drives a match through a
  serialized state instead of holding both fleets in one process (plan AC-1 to AC-3).
- **FR-031** — proved by absence: no network or account code ships, and the app runs offline.

Scenario count is now 24 (US1 7, US2 6, US3 6, US4 5).

### Findings 1 and 2 — closed

- Finding 1 (architecture detail in requirements) — closed in iteration 4 by the move to the plan.
- Finding 2 (uncovered requirements) — closed in iteration 2; FR-014, FR-027, FR-032 and FR-033 are
  covered by US1 scenario 6, US1 scenario 7, US4 scenario 4 and US3 scenario 6 respectively, and
  re-checked here.

### Minor observations, not failures

- `SC-006` ("360x640 logical-pixel portrait") is measurable and verifiable, but describes a device
  constraint more than a user outcome. Acceptable as written.
- `FR-015` (0.5–1 second AI pause) is testable but sits close to the "no implementation detail"
  line; the user-facing framing is "the player can follow what the AI did".
- `SC-005` covers 20 scripted matches; it does not state that both first-shot orderings are covered.
  Fine while the player always starts, but it must be extended if a coin toss is adopted.
- The vacant FR numbers 028 and 029 are intentional; see above.

### Status

**Passing — 16/16.** `plan.md` was generated with a passing Constitution Check on 2026-11-12 and is
awaiting review before task generation.
