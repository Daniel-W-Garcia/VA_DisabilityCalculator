# VA Disability Calculator

This is a .NET MAUI application built in C# that helps users estimate combined VA disability ratings and compensation based on disability percentages and dependent information.

In addition to the calculator, the app has a Games screen, opened from the Games button at the bottom of the calculator. It lists Knight’s Tour, Power Up and Sudoku.

## Features

### VA Disability Calculator
- Combine multiple disability percentages into a single rounded combined rating
- Mark ratings as bilateral to apply the VA bilateral factor
- Combined value, VA rating and monthly amount stay visible while you scroll
- Estimate compensation based on:
  - marital status
  - number of parents
  - children under 18
  - children over 18 in school
- Uses database-backed compensation rate lookups
- Supports additional dependent-related adjustments for eligible ratings

### Knight’s Tour Game
- Play an interactive Knight’s Tour puzzle
- Restart the game and choose a starting position
- Tracks moves and win/loss state

### Power Up Game
- Slide the tiles on a 4x4 board; equal tiles merge and double
- Choose a goal from 1,024 to 8,192, or play Endless
- Swipe the board or use the arrow buttons; Undo takes back one move
- Your game, best score and highest tile are kept on the phone

### Sudoku Game
- Classic 9x9 puzzles made on the phone, each with exactly one solution
- Three levels: Easy, Medium and Hard, graded by the reasoning they need
- No hints and no marking of wrong numbers; when the grid is full the game says only whether it is solved
- Notes, Erase and Undo; an optional timer with a best time for each level
- Your puzzle, notes and time are kept on the phone


## How It Works

The calculator logic combines disability ratings by sorting them from highest to lowest, applying each percentage against the remaining non-disabled portion and rounding to a whole number after each step (as 38 CFR 4.25 does), then rounding the final result to the nearest 10%, capped at 100%.

Ratings marked bilateral (both arms, both legs or paired skeletal muscles) follow 38 CFR 4.26: they are combined, 10% of that value is added and rounded to a whole number, and the result counts as one rating among the others. If the final rating would be higher with some of them left out of that calculation, they are left out, as paragraph (d) of the regulation requires.

Compensation is then calculated using the combined rating and dependent information through a database-backed lookup.

## Getting Started

### Prerequisites

To build and run this project, you should have:

- **Visual Studio 2022 or later**
- **.NET MAUI workload**
- Appropriate platform tooling depending on your target:
  - Android SDK
  - Xcode/macOS tooling for iOS or Mac Catalyst
  - Windows SDK for Windows builds

### Clone the Repository

```bash
git clone https://github.com/Daniel-W-Garcia/VA_DisabilityCalculator.git
cd VA_DisabilityCalculator
```

### Open the Project

Open the solution file in Visual Studio:

```text
VACalculator.sln
```

### Run the App

From Visual Studio:
1. Select your target platform
2. Choose an emulator, simulator, or local machine
3. Build and run the project

### Run the Tests

The rating math is checked against every cell of VA's Combined Ratings Table (38 CFR 4.25, Table I). The tests need only the .NET SDK, not the MAUI workload:

```bash
dotnet test VACalculator.Tests
```

`./publish-android.sh` runs them before it builds the signed release bundle.

## Usage

### VA Calculator
1. Add one or more disability percentages
2. Set dependent information such as spouse, parents, and children
3. View:
   - combined disability rating
   - estimated compensation

### Knight’s Tour
1. Tap Games at the bottom of the calculator, then Knight’s Tour
2. Select a starting square
3. Continue making valid knight moves until no legal moves remain or the tour is completed

### Power Up
1. Tap Games at the bottom of the calculator, then Power Up
2. Swipe the board, or tap an arrow button, to slide every tile that way
3. Two equal tiles that meet become one tile of twice the value
4. Reach your goal tile to win, then keep going or start a new game

### Sudoku
1. Tap Games at the bottom of the calculator, then Sudoku
2. Tap a cell, then a number; Erase empties the cell and Undo takes back your last change
3. Turn Notes on to pencil small numbers into an empty cell instead
4. Fill the grid so every row, column and box has 1 to 9; turn on Timer to see your time
5. New Game starts another puzzle at the level you choose

## Notes

- Compensation values are based on the app’s included local rate data.
- This project is intended as a utility app and should not be treated as an official government calculator.
- Always verify benefit information against official VA sources before making financial or benefits decisions.

## Contributing

Contributions, suggestions, and bug reports are welcome.

If you want to contribute:
1. Fork the repository
2. Create a feature branch
3. Make your changes
4. Open a pull request

## Author

**Daniel W. Garcia**  
GitHub: `Daniel-W-Garcia`
