# Feature Specification: Battleship – Single Player vs. AI

**Feature Branch**: `001-battleship-game`

**Created**: 2026-11-10

**Status**: Draft

**Input**: User description: "Battleship game built with .NET MAUI: a single player plays a classic 10x10 Battleship match against a simple AI opponent, with the game engine and rules structured so online two-player multiplayer can be added later"

## Clarifications

### Session 2026-11-10

- Q: Should v1 ship one fixed AI difficulty, or let the player choose between difficulty levels? → A: One fixed difficulty (random legal targeting plus adjacent follow-up after a hit); no difficulty selector in v1.
- Q: If the app is fully closed mid-match, should the in-progress match be restored when the app is opened again? → A: Persist the in-progress match to local storage and offer to resume it on next launch.
- Q: Can the player leave a match before it ends, and how should an abandoned match affect the session tally? → A: Allow abandoning; the match is discarded and not recorded, so only completed matches count.
- Q: Should the AI's shot be revealed instantly, or after a deliberate short pause so the player can follow what the AI did? → A: After a deliberate pause of roughly 0.5–1 second.
- Q: Must hits, misses and sunk ships be distinguishable without relying on colour alone? → A: Yes; each marker carries a distinct shape or symbol in addition to colour.

### Session 2026-11-12

- Q: Should v1 restore an in-progress match after the app process has been terminated? → A: No. Resume after process termination is deferred to v2 (see `specs/roadmap.md`); v1 guarantees only that state survives device rotation and brief backgrounding.

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Play a complete match against the AI (Priority: P1)

A player opens the app, gets a fleet placed on their board, and takes turns firing at the opponent's hidden board while the AI fires back. The match ends when every ship on one side is sunk, and the player is told who won.

**Why this priority**: This is the game. Without a playable match there is no product, and every other story is an enhancement layered on top of it.

**Independent Test**: Launch the app with the fleet pre-placed by the system, exchange fire until one side loses all five ships, and confirm the win/loss result is shown.

**Acceptance Scenarios**:

1. **Given** a new match has started, **When** the player taps an un-fired cell on the opponent's board, **Then** that cell is revealed as a miss or a hit, and the AI immediately takes its own shot.
2. **Given** the player's shot hits an enemy ship, **When** the shot resolves, **Then** the cell is marked as a hit and the ship's name is reported as hit (and as sunk when it was its last remaining section).
3. **Given** the AI's shot hits a player ship, **When** the shot resolves, **Then** the affected cell on the player's own board is marked as a hit.
4. **Given** all five of the AI's ships have been sunk, **When** the final shot resolves, **Then** the match ends immediately with a victory result for the player and no further shots can be fired.
5. **Given** all five of the player's ships have been sunk, **When** the final AI shot resolves, **Then** the match ends immediately with a defeat result and no further shots can be fired.
6. **Given** the player is about to start a match, **When** they look for difficulty options, **Then** no difficulty selector is presented and the match always runs at the single built-in difficulty.
7. **Given** a match is in progress, **When** the app is briefly backgrounded or the device is rotated, **Then** both boards, the shot history and the current turn are preserved exactly, with no shot lost and no turn skipped.

---

### User Story 2 - Place the fleet manually (Priority: P2)

Instead of accepting a pre-placed fleet, the player positions each of the five ships on their own board, rotating and moving ships until the layout is valid, then starts the match.

**Why this priority**: Placement is a core part of Battleship's strategy and the main source of replay variety, but the P1 story already delivers a playable game without it.

**Independent Test**: Start a new match in manual mode, place all five ships, and verify the match starts only when the layout is legal.

**Acceptance Scenarios**:

1. **Given** manual placement has started, **When** the player drags a ship to a legal position and rotates it, **Then** the ship preview shows its occupied cells and the position is accepted.
2. **Given** a ship would extend beyond the board edge, **When** the player attempts to place it there, **Then** the placement is rejected and the ship returns to a legal position.
3. **Given** a ship would overlap a ship already placed, **When** the player attempts to place it there, **Then** the placement is rejected and the existing layout is unchanged.
4. **Given** fewer than five ships are placed, **When** the player views the start action, **Then** starting the match is unavailable and the app states how many ships remain to be placed.
5. **Given** all five ships are placed legally, **When** the player starts the match, **Then** the AI fleet is generated and the first turn begins.
6. **Given** placement has started and at least one ship is unplaced, **When** the player requests a random layout, **Then** every unplaced ship is placed automatically in a legal configuration and the player can start the match without further placement work.

---

### User Story 3 - Understand the state of the game at a glance (Priority: P3)

While playing, the player can tell whose turn it is, how many ships each side has left, which cells have been fired at, and what just happened, without guessing.

**Why this priority**: Clear feedback is what makes the P1 match actually playable on a phone screen; it is polish that directly affects comprehension but does not change the rules.

**Independent Test**: Play several turns and confirm turn ownership, remaining ship counts, shot history, and messages for hit / miss / sunk / win / loss are all accurate.

**Acceptance Scenarios**:

1. **Given** a match is in progress, **When** the player looks at both boards, **Then** the opponent's board shows only fired-at cells and never reveals un-hit ship positions.
2. **Given** the player's board is displayed, **When** it is the AI's turn, **Then** the player's own ships and all received shots are visible.
3. **Given** a shot has just resolved, **When** the player reads the status area, **Then** it reports the outcome (miss, hit, or which ship was sunk) and whose turn is next.
4. **Given** a match is in progress, **When** the player reviews the ship rosters, **Then** each side's remaining fleet is shown with sunk ships clearly distinguished from surviving ones.
5. **Given** the AI is taking its turn, **When** the shot is resolving, **Then** input on the opponent's board is blocked so the player cannot fire out of turn.
6. **Given** cells are marked as a miss, a hit, or a sunk ship section, **When** the player views them without relying on colour, **Then** each state is still distinguishable by its distinct shape or symbol alone.

---

### User Story 4 - Continue after a match ends (Priority: P4)

After a win or loss the player can immediately start another match, optionally returning to manual placement, and can see how many matches they have won in this session.

**Why this priority**: Rematch flow is cheap to add once the match lifecycle exists and is what turns a demo into something a player keeps opening.

**Independent Test**: Finish a match, start a new one, and confirm board state is fully reset and the session tally incremented.

**Acceptance Scenarios**:

1. **Given** the match has ended, **When** the player selects rematch, **Then** a new match starts with both boards cleared and ships freshly placed.
2. **Given** the match has ended, **When** the player starts a new match, **Then** the previous result is recorded in the session tally (wins, losses, matches played).
3. **Given** at least one match has been completed, **When** the player opens the home/status screen, **Then** the current session record is displayed.
4. **Given** a match is in progress, **When** the player chooses to abandon it and return home, **Then** the match and any pending AI turn are discarded and the session tally is unchanged.
5. **Given** the app has just been launched, **When** the home screen appears, **Then** it offers starting a new match and, once at least one match has been completed, shows the session record, and it offers no quit or exit action.

---

### Future Scope – Online multiplayer (not in this release)

Two players on separate devices playing the same match is explicitly deferred. It is documented here because it constrains how the game must be built now: match rules and turn logic must live outside the UI and must not depend on both fleets being in the same process memory.

### Edge Cases

- Tapping a cell that has already been fired at must be ignored, with no turn consumed.
- Tapping outside the game board or during the AI's turn must be ignored, with no turn consumed.
- The AI must never fire twice at the same cell, and must reveal no information about the player's fleet beyond the outcome of its own shots.
- A ship sunk on the last shot of the game must still be reported before the win/loss result appears.
- Ships may be adjacent to each other; only overlap and out-of-bounds placement are illegal.
- If the app is backgrounded or the screen rotates mid-match, the match state must not be corrupted and the current turn must remain correct.
- A match must never end in a draw state or continue after one side's fleet is fully sunk.

## Requirements *(mandatory)*

### Functional Requirements

**Board, fleet, and rules**

- **FR-001**: The game MUST use a square 10x10 grid per player, with columns lettered A–J and rows numbered 1–10 for unambiguous targeting.
- **FR-002**: Each player MUST have exactly five ships: Carrier (5 cells), Battleship (4), Cruiser (3), Submarine (3), and Destroyer (2), totaling 17 occupied cells.
- **FR-003**: Ships MUST be placed either horizontally or vertically, fully inside the board, and must not overlap another ship.
- **FR-004**: A ship MUST be reported as sunk only when every one of its cells has been hit.
- **FR-005**: A player MUST lose the match when all five of their ships are sunk; the match MUST end on that shot.
- **FR-006**: Each cell MUST be firable at most once per match by each side.

**Turn flow**

- **FR-007**: The player and the AI MUST alternate single shots, starting with the player, with no extra turn granted for a hit.
- **FR-008**: The system MUST reject any player shot taken when it is not the player's turn, or aimed at an already-fired cell, without consuming a turn.
- **FR-009**: The system MUST record and expose the outcome of every shot: miss, hit, or hit that sank a named ship.
- **FR-010**: The system MUST NOT allow play to continue after a match has ended.

**AI opponent**

- **FR-011**: The AI MUST place its fleet in a legal random configuration unseen by the player until cells are hit.
- **FR-012**: The AI MUST never fire at a cell it has already fired at.
- **FR-013**: The AI MUST resolve its turn without requiring player input and MUST return control to the player when its turn completes.
- **FR-014**: The AI MUST offer a single fixed difficulty in v1, and the app MUST NOT present a difficulty selector; selectable or adaptive difficulties are a later increment.
- **FR-015**: The AI MUST reveal each shot after a deliberate, perceptible pause (target 0.5–1 second) so the player can follow what it did, and MUST complete the shot and hand back the turn within one second.

**Presentation and feedback**

- **FR-016**: The app MUST show the player's own board and the opponent's board simultaneously on one screen without scrolling on a typical phone in portrait orientation.
- **FR-017**: The opponent's board MUST show only fired-at cells and MUST NOT reveal un-hit ship positions.
- **FR-018**: The app MUST display remaining ships per side, identifying which are sunk.
- **FR-019**: The app MUST display a status message describing the most recent shot and whose turn is next.
- **FR-020**: The app MUST block board input while the AI is resolving its turn.
- **FR-021**: The app MUST display an unambiguous victory or defeat result at the end of a match.
- **FR-033**: Every cell marker (miss, hit, sunk ship section) MUST combine a distinct shape or symbol with its colour, so cell state is distinguishable without colour perception.

**Placement**

- **FR-022**: The app MUST offer manual ship placement one ship at a time in fleet order (Carrier, Battleship, Cruiser, Submarine, Destroyer): each ship is dropped on the board, repositioned and rotated while pending, then confirmed before the next ship is offered. A pending ship MAY be cancelled, returning it to unplaced.
- **FR-023**: The app MUST offer a random legal fleet layout as an alternative to manual placement, available before the first ship is placed and at any later point during placement, so a player can skip manual placement entirely.
- **FR-024**: The app MUST prevent starting a match until all five ships are placed legally, and MUST state what is missing.

**Session and continuity**

- **FR-025**: The app MUST allow starting a new match from the result screen, fully resetting prior match state.
- **FR-026**: The app MUST track wins, losses, and matches played for the current session.
- **FR-027**: The in-progress match MUST survive device rotation and brief app backgrounding without losing a placed ship, a resolved shot, or the current turn. Persisting a match across process termination — and offering it for resumption on the next launch — is deferred to v2; v1 MUST remain fully playable without reading any stored match data.
- **FR-032**: The app MUST let the player abandon an in-progress match and return to the home screen. The abandoned match, including any pending AI turn, MUST be discarded and MUST NOT be recorded in the session tally.
- **FR-034**: On launch the app MUST present a home screen that offers starting a new match and, once at least one match has been completed, shows the session record. The home screen MUST NOT assume a match is in progress or that any match has been completed. It MUST NOT offer a quit or exit action: application lifetime is managed by the operating system.

**Multiplayer readiness**

*(FR-028 to FR-030 were moved to `plan.md` as architecture constraints on 2026-11-12; the observable consequence is all that remains here, and those numbers are now vacant.)*

- **FR-030**: The outcome of a match MUST NOT depend on both fleets being held in one process, so the same rules can later be driven by a remote opponent.
- **FR-031**: No v1 functionality may require a network connection or user account.

### Key Entities *(include if feature involves data)*

- **Game (Match)**: One playthrough. Holds both boards, whose turn it is, the ordered shot history, and the final result (in progress / victory / defeat).
- **Board**: A 10x10 grid owned by one side. Holds that side's ships and the record of which cells the opponent has fired at.
- **Ship**: A named vessel with a fixed length, an orientation, a set of occupied coordinates, and a count of how many of its cells are hit. Derived state: afloat or sunk.
- **Shot**: A single attack — the target coordinate, who fired it, and the outcome (miss, hit, or hit-and-sank with the ship name).
- **Fleet layout**: The complete assignment of all five ships to positions on one board; must always be legal (in bounds, non-overlapping).
- **Opponent**: The party taking the other turns. In this release it is always an AI opponent; the concept exists separately because a remote human replaces it later.
- **Session record**: Wins, losses, and matches played on this device in the current session. Only completed matches are counted; abandoned and discarded matches are not.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A new player can start a match and fire their first shot within 60 seconds of opening the app, without reading instructions.
- **SC-002**: A full match can be completed in under 5 minutes on a mid-range phone.
- **SC-003**: 100% of illegal actions (repeat cell, out-of-turn shot, out-of-bounds or overlapping placement) are prevented, with no state change and no turn consumed.
- **SC-004**: Every shot's outcome is reflected on screen within 300 milliseconds of the tap, and the AI's reply is revealed after a perceptible pause within 1 second.
- **SC-005**: A match played to completion on one device produces the correct win/loss result in 100% of runs, verified over at least 20 scripted matches covering edge layouts.
- **SC-006**: Both boards, both fleet rosters, and the current turn are visible without scrolling or zooming on a 360x640 logical-pixel portrait screen.
- **SC-007**: Rotating the device mid-match never loses a turn, a shot, or a placed ship.
- **SC-008**: A player can name any target cell from the board labels alone — columns A–J and rows 1–10 — without instructions or trial and error, as demonstrated by a first-time player naming three cells on request.

## Assumptions

- Target is a phone app for Android and iOS, played in portrait by a single local player; desktop, tablet-optimized layouts, and web targets are out of scope for v1.
- English-only, single-locale user interface; no localization framework required yet.
- The user plays offline; no account, sign-in, cloud sync, or analytics in this release.
- One player and one AI per match; hot-seat (two humans on one device) is not included.
- Standard Hasbro-style fleet sizes on a 10x10 board; variant rules (salvo mode, aircraft, submarines moving, different board sizes) are out of scope.
- Ships may touch each other; only overlap and out-of-bounds placement are considered illegal.
- The player always takes the first shot; there is no coin toss.
- The AI is intentionally simple (random legal targeting with a basic follow-up on adjacent cells after a hit) and is the only difficulty in v1 — no difficulty selector; a strong or adaptive AI is a later increment.
- Session statistics are kept for the current app session only; a result finished after a relaunch counts toward that new session's tally.
- The home screen is the launch surface and the future entry point for additional modes (online multiplayer, v3), so it must stay valid with no match in progress and no completed matches to report.
- Nothing is written to device storage in v1: the in-progress match lives in memory and is lost if the app process is terminated. Resuming across a process restart is deferred to v2 — see `specs/roadmap.md`.
- Multiplayer is a future feature whose requirements will be specified separately. This spec records only the observable consequence that keeps it possible — a match's outcome must not depend on both fleets being held in one process (FR-030) — plus the guarantee that v1 needs no network or account (FR-031). The internal structure chosen to satisfy FR-028 is a plan-level decision.
- No visual designs, assets, or branding are prescribed here; those belong to the plan and implementation phases.
