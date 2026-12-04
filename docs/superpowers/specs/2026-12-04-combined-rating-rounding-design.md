# Combined rating: match VA's rounding (v2.1.3)

Status: approved 2026-12-04
Date: 2026-12-04

## Why

A Play review reported that the app's percentage before rounding was wrong: VA's
calculator said one more 30% rating would reach 100%, the app said it would take
40% or more. The reviewer is right.

38 CFR 4.25 combines ratings highest first and takes a **whole number from the
combined ratings table after every step**. The app carries decimals through all
steps and rounds once at the end. Across every set of 2 to 7 ratings (10% to 90%),
the final rating differs for 234 of 11,430 sets (2.0%).

| Ratings | App today | VA method |
|---|---|---|
| 60, 30, 10 | 74.8 → 70% | 75 → 80% |
| 90, 40, 10 | 94.6 → 90% | 95 → 100% |
| 30, 20, 10, 10 | 54.64 → 50% | 55 → 60% |
| 90, 20, 10 (+30) | 92.8, then 94.96 → 90% | 93, then 95 → 100% |

The last row is the reviewer's situation.

## Goals

- The combined value and the final rating match 38 CFR 4.25 for every input the
  app accepts.
- The value shown before rounding ("Running Percentage") is VA's whole-number
  combined value, shown next to the final rating.
- The math is covered by automated tests built from the regulation, so "matches
  VA" is checked on every build.

## Not in this change

- Bilateral factor (38 CFR 4.26). Next project, designed with the screen layout.
- Main screen layout (results visible without scrolling).
- More games and the games menu.
- Compensation rates and dependents logic. Unchanged.

## What would make this a failure

- Any combination where the app shows a different combined value or final rating
  than VA's table gives.
- A displayed "before rounding" number that VA would never produce (a decimal).

## Constraints

- .NET 10 MAUI, Android. Built and tested on Ubuntu.
- The app project lives at the repository root and compiles every `.cs` file
  under it, so a test project in a subfolder must be excluded from the app build.
- The math must be testable without MAUI or the database.

## Approaches considered

1. **Formula, rounded at each step.** Combine with `a + (100 - a) × b / 100`,
   round half up to a whole number after each step. Small and readable. Risk: if
   any cell of VA's printed table differs from the formula, the app would differ
   too.
2. **Embed VA's table as a lookup.** Literally the regulation. About 700 numbers
   to transcribe into app code, and a typo there becomes a wrong rating.
3. **Formula in the app, VA's table in the tests.** The app uses the formula.
   The tests hold a copy of the table from the regulation and check every cell
   against the formula. If a cell differs, the test fails and that cell becomes
   an explicit, documented exception in the app.

**Chosen: 3** (Claude's call; the owner asked for the outcome "exactly as VA" and
left the method open). It keeps the app code small while still proving agreement
with the table itself.

## Design

**New file `RatingCombiner.cs`**, with no MAUI or database dependencies:

- `Combine(IEnumerable<int> ratings) -> int`: sorts highest first, combines step
  by step using integer arithmetic with round-half-up
  (`c + ((100 - c) * r + 50) / 100`), caps at 100. Empty input gives 0; a single
  rating is returned as is.
- `ToFinalRating(int combined) -> int`: nearest multiple of 10, values ending in
  5 go up, capped at 100.

**`CalculateRate.cs`**: `GetRawDisabilityRating` and `CombineDisabilityRatings`
are removed; callers use `RatingCombiner`.

**`CalculationViewModel.cs`**: `UnroundedRating` becomes `int?`.
`UnroundedRatingText` shows a whole number (`75%`), or `--%` when empty.
`CombinedRating` comes from `ToFinalRating`. Labels on screen stay as they are.

**Tests**: new xUnit project `VACalculator.Tests/` (plain `net10.0`) that compiles
`RatingCombiner.cs` by linking the file, so it never needs the Android workload.
The app `.csproj` excludes `VACalculator.Tests/**` from its own build. Cases:

- The regulation's worked examples: 60/40/20 → 76 → 81 → 80%; 50/30 → 65 → 70%;
  40/20 → 52 → 50%.
- The four rows in the table above.
- Every cell of Table I in 38 CFR 4.25 against `Combine(row, column)`.
- Edge cases: no ratings, one rating, a 100% rating, many small ratings.

**Version**: 2.1.3, version code 19.

## Left to the builder

- Transcribing Table I into a test data file from the regulation text, and
  checking the transcription (row and column counts, spot checks against the
  quoted examples).
- One reading of the table during research gave 94 for "93 with 30", where the
  formula gives 95. Confirm that cell against the regulation. If the printed
  table really differs from the formula anywhere, add those cells to the app as
  named exceptions and say so in the release notes.
- Test names and file layout inside the test project.
