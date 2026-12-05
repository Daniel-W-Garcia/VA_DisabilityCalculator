# Number puzzle: slide, merge, double (working name "Double Up")

Status: awaiting approval
Date: 2026-12-05

## Why

The owner wants more offline games in the app as a small extra. The Games
screen exists (one card per game); this is the second card. The owner asked
for a slide-and-merge game with doubling tiles, in the style of the many
games of that kind.

## What it is

A 4x4 board of numbered tiles. A swipe slides every tile as far as it goes in
that direction. Two equal tiles that meet merge into one tile of double the
value (2, 4, 8, 16 and up). After every move that changes the board, one new
tile appears in an empty cell. The player picks a goal tile; reaching it ends
the game with a win, and the player may keep going. The game is lost when the
board is full and no two neighbours are equal.

It has its own name, its own look and its own screen design. It does not use
another game's name, colours, typeface or layout.

## Goals

- Playable in one hand, offline, with no account, no ads and no permissions.
- An end: the player chooses a goal of 1024, 2048, 4096, 8192 or Endless.
- Best score and highest tile are remembered on the phone.
- A game in progress survives leaving the screen, leaving the app and the
  app being closed by the system.
- Playable without swiping: four arrow buttons do the same as the four
  swipes, and with them the game can be played with TalkBack.

## Not in this change

- Sounds, vibration, leaderboards, sharing, sign-in, anything online.
- Other board sizes.
- More than one step of undo.
- Sudoku and later games.
- Version number: stays 2.2 (code 20), which has not been published.

## What would make this a failure

- Any new Android permission. The release build declares none today and
  must still declare none.
- A rule error: a tile merging twice in one move, a new tile appearing after
  a move that changed nothing, a win or loss declared wrongly.
- Losing a long game because the player pressed back, switched apps or the
  phone closed the app.
- Tile numbers cut off or unreadable: at 200% system font, on a 360 dp wide
  phone, in dark theme, or for large values (five digits in Endless).
- A swipe on the board being taken by the page (scrolling) or triggering
  Android's back gesture so often that the game is unpleasant.
- A crash on a damaged saved game. It must start a fresh game instead.

## Constraints

- .NET 10 MAUI, Android. Shell navigation; games are listed in
  `GameCatalog.cs` and registered as routes in `AppShell.xaml.cs`.
- Game rules live in one class with no MAUI dependency, tested from
  `VACalculator.Tests` (as `RatingCombiner` and `GameCatalog` are).
- Storage through MAUI `Preferences` only (no files, no database, no
  permission).
- The app supports light and dark theme and Android's largest font size.

## Approaches considered

1. **Slide and merge, equal tiles double.** Chosen by the owner on
   2026-12-05 ("I like slide to merge"; "use base 2").
2. Slide and merge to a sum of ten (tiles 1 to 9, a ten clears). Claude's
   first proposal; plays differently. The owner preferred doubling.
3. Tap a group of equal tiles to fuse them, with tiles falling. Taps only,
   slower game. Not chosen.
4. Drop tiles into columns. Furthest from what the owner described. Not
   chosen.

## Rules (decided)

- Board 4x4. A new game starts with two tiles.
- A new tile is a 2 nine times in ten and a 4 otherwise, in an empty cell
  chosen at random.
- A move slides all tiles toward one edge. Along each row or column, working
  from the edge the tiles move toward, two equal neighbours (after sliding)
  merge once. A merged tile does not merge again in the same move: 2 2 2 2
  becomes 4 4, not 8; 2 2 2 becomes 4 2; 4 4 8 becomes 8 8.
- A move that changes nothing is not a move: no new tile, no score, nothing
  to undo.
- Score: each merge adds the value of the tile it creates.
- Goal: 1024, 2048, 4096, 8192 or Endless. There are two values. The
  **chosen goal** is the player's setting, remembered between games; a new
  game starts with it. The **target** belongs to the game in progress and
  starts equal to the chosen goal.
- The game is won the first time the highest tile is at or above the
  target. The player is told once and chooses "Keep going" or "New game".
- Keep going raises this game's target to the first step above the highest
  tile on the board (Endless if there is none) and play continues. It does
  not change the chosen goal, so the next new game starts at the player's
  own setting again.
- The goal control on the screen shows this game's target. Picking a value
  there sets both the chosen goal and the target. If the highest tile
  already meets the new target, that is a win, announced once.
- Lost: the board is full and no two neighbouring tiles are equal. The
  player is shown the score and offered Undo and New game.
- Undo takes back the last move (board, score, and the tile that appeared).
  One step only: after an undo, Undo is unavailable until the next move.
  Undo is allowed after a loss.
- Undo does not change the target, the chosen goal or the records.
- New game asks for confirmation if the current game has a score above
  zero, except from the loss message.

## Screen

```
┌──────────────────────────────┐
│ ←  Double Up                 │
│ Score 1,284      Best 5,120  │
│ Goal [ 2048 ▾ ]  Top tile 128│
│ ┌─────┬─────┬─────┬─────┐    │
│ │  2  │     │  4  │     │    │
│ ├─────┼─────┼─────┼─────┤    │
│ │     │ 16  │     │  2  │    │
│ ├─────┼─────┼─────┼─────┤    │
│ │  8  │ 32  │     │     │    │
│ ├─────┼─────┼─────┼─────┤    │
│ │ 128 │ 64  │  4  │     │    │
│ └─────┴─────┴─────┴─────┘    │
│            [ ▲ ]             │
│       [ ◀ ] [ ▼ ] [ ▶ ]      │
│ [ Undo ]        [ New Game ] │
└──────────────────────────────┘
```

- The board is a square as wide as the screen allows (with side margins so
  swipes do not start at the screen edge). On a screen too short for
  everything, the board keeps a usable size and the page scrolls; a swipe
  that starts on the board still moves tiles.
- Tile colours come from the app's own purple family (`Primary` #512BD4,
  `Secondary` #DFD8F7, `Tertiary` #2B0B98 and steps between), light for low
  values and deep for high ones, with a separate set for dark theme. Number
  on tile has a contrast ratio of at least 4.5 to 1. Values above the last
  defined colour reuse it.
- Tile numbers are sized to fit their tile (smaller for more digits) and do
  not grow with the system font size; every other label does.
- Each cell is readable by TalkBack ("row 2, column 3, 16" or "empty"). The
  arrow buttons are labelled "Slide up" and so on. After a move made with
  TalkBack on, the result is announced (score, and win or loss if any).
- "Top tile" is the highest tile in this game. "Best" is the best score
  ever. The highest tile ever reached is shown with the win and loss
  messages.
- Games card: name "Double Up", description "Slide the tiles. Equal tiles
  merge and double.", route `doubleup`.

## Saved on the phone

- Best score and highest tile ever.
- The chosen goal.
- The game in progress: board, score, its target, whether a win or loss
  message is still waiting to be answered, and what Undo needs. Saved after every move and restored when the screen
  opens. Unreadable or impossible data (wrong size, values that are not
  powers of two) is discarded and a new game starts. A win or loss message
  that was not answered before the app closed is shown again.

## Tests

Rules, from the list above, each with at least one case: sliding in all four
directions; merge once per move (the three examples); no-change move; new
tile placement and value with a fixed random source; score; win at each
goal, win once only, win by changing the goal; keep going raises the target
past steps already met and leaves the chosen goal; a new game uses the
chosen goal;
loss detection (full board with and without a possible merge); undo, undo
twice, undo after loss; save and restore round trip; damaged saved data.

On the emulator: play by swipe and by arrow buttons; reach a goal with a
prepared board; lose with a prepared board; leave and return mid-game; kill
the app and return; light and dark theme; 360 dp at 200% font; release
build still declares no permissions.

## Decisions made without the owner

Claude's calls. Each can be changed.

- **Name "Double Up"** is a placeholder until the owner picks one.
- **Default goal 1024**, the shortest game, since games are a small extra.
- **"Keep going" raises this game's target to the next step not yet
  reached** rather than switching to Endless, and leaves the player's
  chosen goal alone, so a player on 1024 does not drift to Endless.
- **One best score for all goals**, not one per goal.
- **Arrow buttons and TalkBack support** were not asked for; they are there
  because swipes cannot be made with a screen reader.
- **A game in progress is saved.** Knight's Tour is not; this game is much
  longer.
- **No sound or vibration**, in keeping with "nothing intrusive".

## Left to the builder

- How swipes are detected, and how the page avoids scrolling under them.
- Animation, if any. Moves must feel immediate.
- Exact tile colours and number sizes within the rules above.
- Class and file names, and the saved-data format.
- How the win, loss and confirmation messages are shown (the app uses
  Syncfusion popups and MAUI alerts today).
