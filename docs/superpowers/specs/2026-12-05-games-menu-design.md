# Games menu (short design)

Status: approved 2026-12-05
Date: 2026-12-05

## Why

More games are coming (a number puzzle, then sudoku). Today the only way into
a game is a "Knight's Tour Game" button at the bottom of the calculator, so
every new game would need another button there. The owner wants games to stay
a small extra: the calculator is the app.

## Goals

- One "Games" button at the bottom of the calculator, in place of the
  Knight's Tour button.
- A Games screen listing each game as a card: name and a one-line
  description. Tapping a card opens the game.
- Adding a game later means adding one entry to a list and one page.

## Not in this change

- New games. Each gets its own design.
- Any change to the Knight's Tour screen itself.
- A tab bar or any games entry outside the bottom of the calculator.
- Version number. It stays 2.2 (code 20), which has not been published.

## What would make this a failure

- Knight's Tour becoming harder to reach than two taps from the calculator.
- Back not returning game -> Games -> calculator.
- Cards that are cut off at 200% font on a 360 dp wide phone, unreadable in
  dark theme, or unreachable with TalkBack.

## Approaches

1. **A Games screen with a card per game, opened from one button.** Chosen by
   the owner on 2026-12-05 ("games button at the bottom, small extra").
2. A bottom tab bar, Calculator | Games. More visible, but takes screen
   height for good and makes the app read as half games. Rejected by the owner.
3. A list of game buttons on the calculator screen. No new screen, but the
   calculator grows with every game.

## Design

- `GameCatalog.cs`, no MAUI dependencies: a list of games, each with a name,
  a one-line description and a route. One entry now: "Knight's Tour", "Move
  the knight to every square exactly once.", route `knighttour`.
- `GamesPage.xaml`, title "Games", route `games`: a scrolling column of cards
  built from the catalog. Each card looks like the cards on the calculator
  (rounded border, theme colors), shows the name in bold and the description
  under it, and is one tap target that TalkBack reads as "name, description,
  button".
- `MainPage`: the bottom button reads "Games" and opens `games`.
- `AppShell`: registers the `games` route.
- Tests (`VACalculator.Tests`): every catalog entry has a name, a description
  and a route, and no two share a name or a route.
- Checked on the emulator: calculator -> Games -> Knight's Tour and back
  again; light and dark theme; 360 dp at 200% font.

## Claude's calls

- Version stays 2.2 / 20.
- The Knight's Tour description wording.
- Cards rather than a plain list, so later games can carry a small picture.
