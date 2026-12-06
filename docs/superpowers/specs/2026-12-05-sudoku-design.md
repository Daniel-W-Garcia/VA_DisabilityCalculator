# Sudoku

Status: waiting for the owner's approval
Date: 2026-12-05

## Why

The owner wants more offline games in the app as a small extra. Knight's Tour
and Power Up are on the Games screen; Sudoku is the third card. It is part of
the 2.2 rollout, which is not published until the owner says the rollout is
complete.

## What it is

Classic Sudoku: a 9x9 grid in nine 3x3 boxes. Some cells start with a number
(the givens). The player fills the rest so that every row, every column and
every box holds each of 1 to 9 once.

The owner's two decisions, 2026-12-05:

- **No player help.** The game does not tell the player how they are doing.
- **An optional timer.**

## Goals

- An endless supply of puzzles made on the phone, in three difficulties:
  Easy, Medium and Hard.
- Every puzzle has exactly one solution.
- Offline, no account, no ads, no permissions.
- The player's own tools only: pencil-mark notes, erase and undo.
- A timer the player can show or hide.
- A game in progress survives leaving the screen, leaving the app and the app
  being closed by the system.
- Playable with TalkBack, with large fonts and in dark theme.

## Not in this change

- Hints, a "check" button, marking wrong numbers, marking conflicts.
- Highlighting other cells that hold the same number, or the selected cell's
  row, column and box.
- Counts of how many of each number are left to place.
- Notes filled in or tidied up by the game.
- Daily puzzles, puzzle codes, sharing, leaderboards, anything online.
- Sounds and vibration.
- Variants (killer, diagonal, 6x6, 16x16).
- Other games.

## What would make this a failure

- A puzzle with no solution or more than one.
- An Easy puzzle that cannot be finished with the two simplest steps (see
  Difficulty).
- The game showing, before the grid is full, that an entry is right or wrong.
- A given that can be changed or erased.
- A game in progress lost by leaving the screen, rotating the phone or the
  system closing the app.
- A puzzle taking so long to make that the screen looks stuck.
- Any new permission, or the version changing from 2.2 (20).
- A grid whose numbers are cut off or unreadable on a 360 dp wide phone at
  Android's largest font size.

## Constraints

- .NET 10 MAUI, Android. The Games screen lists games from `GameCatalog`.
- The rules, the solver, the puzzle maker, saving and the timer arithmetic
  live in plain C# files with no MAUI dependency, tested from
  `VACalculator.Tests` (as `PowerUpGame.cs` and `PowerUpSession.cs` are).
- Randomness is passed in, so tests can make the same puzzle every time.
- Saved with MAUI `Preferences`, which needs no permission.
- Anything TalkBack must press is a real `Button` (a tap handler on a label is
  not reliably pressable by TalkBack; found while building the Games screen).

## Approaches considered

**Where puzzles come from**

1. **Made on the phone and graded by the reasoning they need.** A full valid
   grid is built at random, numbers are removed while a solver confirms there
   is still exactly one solution, and the result is graded by solving it with
   a fixed set of human steps. Endless puzzles, nothing bundled, and "Easy"
   means something. Costs a solver, a grader and a short wait per puzzle.
2. **A bundled list of puzzles.** Simple and instant, but finite, adds files
   to the app, and the puzzles must come from somewhere with clear rights.
3. **Made on the phone and graded only by how many givens there are.** Less
   code, but the number of givens is a poor measure: some 30-given puzzles are
   trivial and some are very hard, so the three levels would overlap.

**Chosen: 1.** The owner left the how to Claude. It is the only one that gives
both an endless supply and levels the player can trust.

**What happens when the grid is full**

1. **Tell the player once whether it is solved.** If it is not, say only that,
   never where.
2. Say nothing until the grid is correct. A full, wrong grid would then look
   like a frozen game.
3. Mark the wrong cells. Ruled out by "no player help".

**Chosen: 1.**

## Rules (decided)

### The grid

- Givens are fixed. They look different from the player's numbers and cannot
  be changed, erased or given notes.
- The player selects a cell by tapping it, then taps a number from a pad of
  1 to 9. A number in a player cell is replaced by tapping another; **Erase**
  empties the selected cell (its number, or its notes if it has no number).
- **Notes** is a switch. While it is on, the number pad adds or removes small
  pencil marks in the selected empty cell instead of placing a number.
  Placing a number in a cell removes that cell's notes. The game never
  touches the notes in any other cell.
- **Undo** takes back the last change (a number placed, replaced or erased, a
  note added or removed), one step at a time, back to the start of the
  puzzle. Undo history is saved with the game.
- Only the selected cell is highlighted. Nothing else on the grid changes
  colour because of what the player entered.

### Finishing

- The game checks the whole grid after every change that leaves it full: the
  last empty cell being filled, a number being replaced in a full grid, or an
  undo that makes the grid full again.
- Correct: a message says the puzzle is solved, with the difficulty and, if
  the timer is shown, the time and whether it is a best time. It offers
  **New game**. The solved grid stays on screen, locked, if the message is
  closed.
- Not correct: a message says "Not solved yet. Something is out of place."
  and nothing more. The player carries on. The message appears each time the
  grid goes from not full to full while wrong. Replacing a number in a full
  grid that is still wrong afterwards says nothing more.

### Difficulty

Two kinds of step are "simple":

- only one number can go in this cell;
- only one cell in this row, column or box can take this number.

Levels:

- **Easy**: can be finished using the simple steps alone, and starts with at
  least 36 givens.
- **Medium**: cannot be finished with the simple steps alone, but can with
  the next tier added: a number confined to one line inside a box (or one
  box inside a line), and two cells in a unit that share the same two
  candidates (or two numbers confined to the same two cells).
- **Hard**: cannot be finished with all of the steps above. It still has
  exactly one solution.

New game asks for the difficulty, with the last one chosen offered first. If
a game is in progress with at least one entry, New game asks before
discarding it.

### Timer

- The game always counts the time spent on a puzzle: only while the Sudoku
  screen is showing and the puzzle is unsolved. It stops when the player
  leaves the screen or the app, and continues on return.
- A **Timer** switch shows or hides the time. It is off the first time, and
  the choice is remembered.
- With the timer hidden, no time appears anywhere: not on the screen, not in
  the solved message.
- The best time for each difficulty is kept from every solved puzzle, and is
  shown only while the timer is shown.

## Screen

Top to bottom, in portrait:

```
 Sudoku                          (back)
 Easy                    Timer [ off ]
 ┌───────┬───────┬───────┐
 │ 5 3 . │ . 7 . │ . . . │
 │ 6 . . │ 1 9 5 │ . . . │
 │ . 9 8 │ . . . │ . 6 . │
 ├───────┼───────┼───────┤
 │  ...                  │
 └───────┴───────┴───────┘
 [1] [2] [3] [4] [5] [6] [7] [8] [9]
 [Notes: off]  [Erase]  [Undo]
 [New Game]
```

- The grid is a square as wide as the screen allows, with thicker lines
  between the boxes. In landscape the grid is on the left and everything else
  on the right.
- Numbers in the grid are sized to their cell and do not grow with the system
  font, so they always fit. Every other label does grow.
- Givens and the player's numbers differ by colour and weight. All numbers
  have contrast of at least 4.5:1 against their cell in light and dark theme.
  Colours come from the app's purple palette.
- Notes show as small numbers in a 3x3 arrangement inside the cell (1 top
  left, 9 bottom right).
- The number pad and the other controls are real buttons. If they do not fit
  under the grid, that part of the page scrolls; the grid keeps a usable
  size.
- While a puzzle is being made, the grid area shows "Making a puzzle…" and
  the controls do nothing.
- TalkBack: each cell is a button that says its place and content, for
  example "Row 3, column 4, 5, given", "Row 3, column 5, 7", "Row 3,
  column 6, empty", "Row 3, column 7, notes 1, 2". Number buttons say "Place
  5", or "Note 5" while Notes is on. Selecting a cell and changing it are
  announced.

## Saved on the phone

- The game in progress: givens, the player's numbers, notes, undo history,
  difficulty and time so far.
- The last difficulty chosen.
- Whether the timer is shown.
- The best time for each difficulty.

Opening Sudoku continues the saved game. A solved puzzle stays saved: it is
shown locked, with New Game available, and its solved message is shown again
only if it was never answered. With no saved game, it starts an Easy puzzle.
Saved data that cannot be read, or that describes an impossible game (a given
grid without exactly one solution, an entry on top of a given, a value outside
1 to 9), is replaced by a new puzzle at the last difficulty; bad records and
settings fall back to their defaults.

## Games screen

Third card: name "Sudoku", description "Fill the grid so every row, column and
box has 1 to 9.", route `sudoku`.

## Tests

- The solver finds the solution of known puzzles, reports "none" for a
  contradictory grid and "more than one" for an under-filled one.
- For many seeds at each level: the puzzle has exactly one solution; Easy
  finishes with the simple steps and has at least 36 givens; Medium does not
  finish with the simple steps but does with the next tier; Hard does not
  finish with either.
- Making a puzzle stays within a time limit at every level.
- Givens cannot be changed, erased or noted.
- Placing, replacing and erasing; notes on and off; placing a number clears
  that cell's notes and no other cell's.
- Undo takes back each kind of change, in order, to the start.
- A full correct grid is solved; a full wrong grid is not, and stays
  playable; a solved grid is locked.
- Time adds up only while running; pausing and resuming; best time kept per
  level and only improved by a faster solve.
- Save and restore of a game with numbers, notes, undo history and time.
- Damaged or impossible saves, records and settings are replaced as above.
- The Sudoku card is third in the catalog with its route.

## Decisions made without the owner

These are Claude's calls. Each can be changed.

- **A full grid is checked, and the player is told only "solved" or "not
  solved yet".** This is the one thing the game says about correctness. The
  alternative, saying nothing until the grid is right, leaves a full wrong
  grid looking frozen.
- **"No player help" also rules out** same-number highlighting, row, column
  and box highlighting, and counts of numbers left. These do not say whether
  an entry is right, but they do some of the looking for the player.
- **Notes, erase and undo stay.** They are the player's own pencil and
  eraser, not help from the game.
- **The game always counts time; the switch only shows or hides it.** So
  switching it on mid-puzzle shows the true time, and there are no
  half-timed puzzles. Nothing about the time is shown while it is hidden.
- **The timer starts hidden.**
- **Three levels, defined by the reasoning needed** (see Difficulty), not by
  the number of givens.
- **Hard may need reasoning beyond the steps the app knows about.** It never
  needs a guess in principle, since there is one solution, but the app does
  not prove which advanced step unlocks it.
- **Undo goes all the way back and is saved**, unlike Power Up's single step,
  because a Sudoku mistake is often found many entries later.
- **The first puzzle is Easy.**
- **A solved puzzle stays on screen, locked, until the player starts a new
  one**, including after leaving and coming back.
- **Fixing a full, wrong grid is recognised at once**, without the player
  having to empty a cell first.

## Left to the builder

- How the full grid and the puzzle are generated and graded, within the level
  definitions above, and the time limit that counts as "not stuck".
- Exact colours, line weights, sizes and wording.
- The form of the saved data.
- How the difficulty is chosen for a new game (a list, as Power Up's goal).
- Whether puzzles are symmetrical.
