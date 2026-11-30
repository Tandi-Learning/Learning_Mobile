# Feature Specification: Battleship Mobile Game

**Feature Branch**: `001-battleship-mobile-game`

**Created**: 2026-11-20

**Status**: Draft

**Input**: User description: "Build a mobile game based on the the game Battleship"

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Play a complete game against the computer (Priority: P1)

A player opens the app, places their fleet on their own grid (or asks for a random layout), then takes turns firing at the computer's hidden fleet. Every shot immediately shows hit or miss, the computer fires back, and the game ends when one fleet is fully sunk. The winner is announced and the player can start a rematch or return to the menu.

**Why this priority**: This is the game. Without a complete, self-contained match from fleet placement through victory, the product delivers no value at all, so it defines the minimum shippable release.

**Independent Test**: Launch the app, accept a random fleet layout, and play alternating shots until one fleet is destroyed; confirm hit/miss marking, sunk-ship announcements, turn alternation, and the winner screen with rematch and menu options.

**Acceptance Scenarios**:

1. **Given** a new game with no fleet placed, **When** the player confirms a valid fleet layout, **Then** the battle starts and the player takes the first shot.
2. **Given** it is the player's turn, **When** the player selects an untargeted enemy cell, **Then** that cell shows hit or miss immediately and the turn passes to the computer.
3. **Given** it is the computer's turn, **When** the computer fires, **Then** the result appears on the player's own grid and the turn returns to the player.
4. **Given** the player has hit every cell of one enemy ship, **When** the last cell of that ship is hit, **Then** the ship is announced as sunk with its name.
5. **Given** all five ships of either fleet are sunk, **When** the final ship sinks, **Then** the game ends and the winner is shown with rematch and menu actions.

---

### User Story 2 - Choose a difficulty that matches skill (Priority: P2)

Before starting a match the player picks one of two difficulties, Normal or Hard. The Normal opponent fires without a strategy; the Hard opponent hunts near its previous hits and searches the board more efficiently, so the challenge grows as the player improves.

**Why this priority**: A single fixed opponent either bores experienced players or frustrates new ones. Difficulty selection makes the P1 game replayable for a broad audience without changing the core loop.

**Independent Test**: Start one game on each difficulty with the same fleet layout and compare how the computer chooses shots: random targeting on Normal, adjacent follow-up after a hit on Hard.

**Acceptance Scenarios**:

1. **Given** the difficulty selection screen offers exactly Normal and Hard, **When** the player starts a game on Normal, **Then** the computer fires at untargeted cells with no preference for earlier hits.
2. **Given** a game on Hard, **When** the computer has hit a ship but not yet sunk it, **Then** its next shots target cells adjacent to that hit until the ship is sunk or the adjacent cells are exhausted.
3. **Given** a game on Hard with no unresolved hit, **When** the computer fires, **Then** it searches on a spread-out pattern rather than picking cells at random.
4. **Given** a difficulty was chosen for the current match, **When** the player starts a rematch, **Then** the same difficulty is preselected and can be changed.

---

### User Story 3 - Leave and resume an unfinished game (Priority: P3)

The player can close the app or leave mid-match and later return to the exact same game: same fleets, same targeting marks, same turn, same difficulty. They can also deliberately abandon the game after a confirmation.

**Why this priority**: Mobile sessions are short and frequently interrupted. Losing a 10-minute match because the app was backgrounded makes the game feel unreliable, but the P1 loop still works without it.

**Independent Test**: Start a game, fire two shots, force-quit the app, relaunch, choose resume, and confirm the boards, turn, and marks match the moment of exit.

**Acceptance Scenarios**:

1. **Given** a match in progress, **When** the app is backgrounded and brought back, **Then** the same match is still open at the same turn with all marks intact, without passing through the home screen.
2. **Given** a match in progress, **When** the app is terminated and relaunched, **Then** the home screen offers to resume that match.
3. **Given** the home screen offers a resumable match, **When** the player confirms abandoning it, **Then** the match is discarded and a new game can start with no leftover state.
4. **Given** a finished match, **When** the player returns to the home screen, **Then** no resume offer is shown for it.

---

### User Story 4 - See personal results over time (Priority: P4)

The player can view a simple record of matches: games played, wins, losses, win rate, average shots needed to win, and the best (fewest) shots in a win. The record is per device and survives restarts.

**Why this priority**: Progress tracking adds motivation to keep playing, but it is a retention feature layered on a game that must already be fun and reliable.

**Independent Test**: Play and finish three matches with known outcomes, open the record screen, and confirm the counters and averages match those results.

**Acceptance Scenarios**:

1. **Given** no completed matches, **When** the player opens the record screen, **Then** zeroed values are shown with a short encouragement instead of an error.
2. **Given** a finished match, **When** the record screen is opened, **Then** the game is counted once with the correct outcome and shots taken.
3. **Given** a match abandoned before completion, **When** the record screen is opened, **Then** it is not counted as a win or a loss.

---

### Edge Cases

- The player taps the same enemy cell twice, or taps rapidly during the computer's turn: the shot must be rejected with clear feedback and no state change.
- Every ship is placed but the player wants a different layout: placement can be undone or re-randomized until the fleet is confirmed.
- The player attempts to place a ship so that it overlaps another ship or extends past the grid edge: the move is refused and the reason is shown.
- The device rotates or the window is resized mid-placement or mid-turn: placement progress and game state are preserved.
- The app is closed between the player's shot and the computer's reply: on resume the computer's pending shot is resolved before the player may fire again.
- A saved game was written by an earlier app version with an incompatible shape: the player is told the saved game cannot be resumed and a new game can be started.
- The largest supported system font size is enabled: labels and announcements remain readable and no control becomes unreachable.
- Sound and haptics are disabled: every result is still conveyed visually and to a screen reader.
- Both fleets reach one remaining ship: turn order and end-of-game detection remain correct, with exactly one winner.
- A rematch is started immediately after a win: the previous match's state, marks, and statistics are fully cleared before the new one begins.

## Clarifications

### Session 2026-11-22

- Q: How many difficulty levels should the game offer, and what should each one do? → A: Two levels only — Normal, where the computer fires without a strategy, and Hard, where the computer hunts near its previous hits and searches the board more efficiently.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The game MUST present two ten-by-ten grids, one for the player's own fleet and one for the opponent's fleet, with columns labeled A–J and rows labeled 1–10; every cell MUST be addressable by its combined label (for example, "C7"). The opponent's grid MUST conceal every ship cell that has not been hit, revealing only shot results there, while the player's own grid MUST always show their full fleet.
- **FR-002**: Each fleet MUST consist of five ships with lengths 5, 4, 3, 3, and 2 (carrier, battleship, cruiser, submarine, destroyer), and the ship list with remaining lengths MUST be visible during placement.
- **FR-003**: Players MUST be able to place each ship horizontally or vertically by selecting a ship, a starting cell, and an orientation, and MUST be able to reposition a ship before confirming the fleet.
- **FR-004**: The game MUST refuse any placement that overlaps another ship or leaves the grid, and MUST state why the placement was refused.
- **FR-005**: Players MUST be able to request a random layout that places all remaining ships automatically and MUST be able to re-randomize before confirming.
- **FR-006**: Fleet placement MUST require explicit confirmation before the first shot, and the battle screen MUST be unreachable until the fleet is confirmed.
- **FR-007**: On the player's turn, the player MUST be able to fire exactly one shot at any untargeted opponent cell; the cell MUST immediately display hit or miss and MUST never change result afterwards.
- **FR-008**: After the player's shot resolves, the computer MUST take exactly one shot at an untargeted cell of the player's grid, and its result MUST be displayed on the player's own grid.
- **FR-009**: The player MUST always take the first shot of a match, turns MUST alternate one shot at a time, and a hit MUST NOT grant an extra shot.
- **FR-010**: When a ship's final cell is hit, the game MUST announce that the named ship is sunk and mark the whole ship on the owning grid.
- **FR-011**: A match MUST end the moment all five ships of one fleet are sunk, MUST identify the winner, and MUST NOT accept further shots.
- **FR-012**: After a match ends, the player MUST be able to start a rematch with the previous difficulty preselected and changeable before the first shot, or return to the home screen.
- **FR-013**: The player MUST be able to select one of exactly two difficulties, Normal or Hard, before the first shot of a match, and the chosen difficulty MUST visibly govern how the computer selects targets.
- **FR-014**: The computer on Normal difficulty MUST select untargeted cells without using previous hit information; on Hard difficulty it MUST target cells adjacent to an unresolved hit until that ship is sunk or the adjacent cells are exhausted, and MUST otherwise search using a spread-out pattern that skips cells unable to hold any remaining ship.
- **FR-015**: The game MUST persist the full state of an in-progress match (both fleets, all shots and results, current turn, difficulty, elapsed turn count) after every resolved turn.
- **FR-016**: The home screen MUST offer to resume a persisted match and MUST return the player to exactly the recorded turn with all marks intact.
- **FR-017**: Abandoning a match MUST require explicit confirmation, MUST clear the persisted match, and MUST NOT count as a win or a loss.
- **FR-018**: The game MUST record completed matches only, storing outcome, difficulty, and shots fired by the player, and MUST expose games played, wins, losses, win rate, average shots per win, and fewest shots in a win.
- **FR-019**: The game MUST fully function without a network connection; no feature in this release may require connectivity.
- **FR-020**: The game MUST reject any shot at an already-targeted cell or any input received while it is not the player's turn, with visible feedback and no change to game state.
- **FR-021**: Every grid cell MUST expose its coordinate, whether it has been targeted, and its last result to assistive technology, and a complete match MUST be playable with a screen reader alone.
- **FR-022**: Hit, miss, and sunk results MUST be conveyed by shape or text in addition to color, so that the outcome is distinguishable without color perception.
- **FR-023**: The game MUST provide settings for sound effects and haptics that persist across launches, and disabling them MUST NOT remove any visual or assistive feedback.
- **FR-024**: Both grids MUST remain fully visible and operable without clipping in portrait and landscape on the smallest supported phone, including when the largest system font size is enabled.
- **FR-025**: The game MUST remain responsive to input during the computer's turn, MUST show that the computer is thinking, and MUST present each shot result within one second on a mid-range device.

### Key Entities *(include if data involved)*

- **Match**: One played game. Holds difficulty (Normal or Hard), current phase (placement, in progress, finished), whose turn it is, turn count, winner, and start/finish timestamps.
- **Board**: One player's ten-by-ten grid. Belongs to exactly one match and one side (player or computer), and holds cell states and ship placements.
- **Ship**: A named vessel with a fixed length, an orientation, an anchor cell, the cells it occupies, and how many of those cells have been hit.
- **Shot**: A single firing attempt. Holds a target cell, the firing side, the result (miss, hit, sunk), and the order in which it occurred; at most one shot exists per cell per match.
- **Match Record**: A completed match summary used for statistics: outcome, difficulty (Normal or Hard), player shots fired, and completion time.
- **Player Preferences**: Device-local settings the player controls, currently sound and haptics.

### Out of Scope for This Release

- Online or networked multiplayer, accounts, cloud sync, and cross-device continuation.
- Same-device two-player pass-and-play.
- Leaderboards, achievements, in-app purchases, advertising, and social sharing.
- Additional rule variants (different board sizes, salvo fire, extra shot on hit, ships that may not touch) and additional languages.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: A first-time player can reach their first shot within 60 seconds of opening the app without reading instructions.
- **SC-002**: At least 90% of first-time testers complete a full match without outside help.
- **SC-003**: 95% of shots show their result within one second of the tap on a mid-range phone, measured across 100 consecutive shots.
- **SC-004**: A screen-reader user can complete an entire match, from fleet confirmation to winner announcement, without sighted assistance, with every cell announcing its coordinate and result.
- **SC-005**: 100% of tested interruptions (backgrounding, force-quit, device rotation) resume the match with boards, marks, and turn identical to the moment of interruption.
- **SC-006**: No grid, ship list, or result text is clipped or unreachable on the smallest supported phone in either orientation, at the largest supported font size.
- **SC-007**: On Hard difficulty the computer averages no more than 65 shots to win, versus roughly 95 on Normal, measured over 20 simulated matches from fixed, seeded fleet layouts.

## Assumptions

- The release is a single-player game against the computer; same-device two-player and online play are deliberately deferred.
- Classic rules apply unless stated otherwise: ten-by-ten grids, five ships, player moves first, one shot per turn, no bonus shot on a hit, and ships may be placed adjacent to one another.
- "Sunk" is announced per ship as soon as its last cell is hit; the match ends only when the whole fleet is sunk.
- One in-progress match is kept at a time; starting a new game replaces any abandoned match after confirmation.
- All progress and statistics are stored on the device only, survive app restarts, and are removed when the app's data is cleared.
- The interface language is English for this release; user-facing text is expected to be centralized so future localization does not require rework.
- The game is the app's primary experience; existing sample screens in the codebase are not part of this feature and are expected to be replaced or hidden during planning.
- Target devices are phones and tablets running the platforms the app already supports, in portrait and landscape, with the smallest supported width treated as 360 logical pixels.
- A player is assumed to have a working device with sound available but not necessarily enabled.
- Difficulty is fixed for the duration of a match: it is chosen before the first shot and can only change by starting a new match.
