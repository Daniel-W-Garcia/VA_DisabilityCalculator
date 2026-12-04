# Combined Rating Rounding Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Make the app's combined disability rating match 38 CFR 4.25 by rounding to a whole number after every combining step, and prove it with tests.

**Architecture:** A new MAUI-free class, `RatingCombiner`, holds the math. A plain `net10.0` xUnit project compiles that one file by link and tests it against the regulation's examples and its full Table I. The view model switches to `RatingCombiner`, and the old decimal-carrying methods are deleted.

**Tech Stack:** C# / .NET 10, .NET MAUI (Android), xUnit.

**Spec:** `docs/superpowers/specs/2026-12-04-combined-rating-rounding-design.md`

## Global Constraints

- Combine highest rating first; after each step the value is a whole number, rounded half up.
- Final rating: nearest multiple of 10, values ending in 5 go up, capped at 100.
- The value shown before rounding is a whole number with no decimals (`75%`); `--%` when there are no ratings.
- `RatingCombiner.cs` must not reference MAUI, SQLite, or any app type.
- The test project targets plain `net10.0` and must build and run without the Android workload.
- The app project must not compile anything under `VACalculator.Tests/` or `docs/`.
- App version 2.1.3, version code 19 (all five `<ApplicationVersion>` entries).
- Bilateral factor, screen layout, games, compensation rates: not touched.
- Work on branch `fix/combined-rating-rounding`. Commit per task. Do not push; the owner decides when.
- Command-line builds use `VACalculatorApp.csproj`, never the `.sln` with `-f net10.0-android` (the test project has no Android target).

## Review Focus

Inputs the spec implies but does not spell out. Each is pinned by a test in the task named.

1. **Ratings tapped in any order** (10, then 60, then 30) give the same result as highest-first. Task 1.
2. **A value ending in 5 at the final step** (65, 75, 95) rounds up, and 94 rounds down to 90. Task 1.
3. **Many ratings or a 100% rating** never produce more than 100. Task 1.
4. **A rating outside 0 to 100** (the buttons cannot send one, but the command parses any integer) is rejected with `ArgumentOutOfRangeException` instead of producing a nonsense percentage. Task 1.
5. **Removing the last rating** returns both displays to `--%`, not `0%`. Task 3 (manual check on the emulator; the view model is MAUI-bound and has no test project).

---

### Task 1: `RatingCombiner` with the regulation's examples

**Files:**
- Create: `RatingCombiner.cs`
- Create: `VACalculator.Tests/VACalculator.Tests.csproj`
- Create: `VACalculator.Tests/RatingCombinerTests.cs`
- Modify: `VACalculatorApp.csproj` (first `<PropertyGroup>`)
- Modify: `VACalculator.sln`

**Interfaces:**
- Produces: `namespace VACalculatorApp; public static class RatingCombiner` with
  `public static int Combine(IEnumerable<int> ratings)` and
  `public static int ToFinalRating(int combined)`.

- [ ] **Step 1: Create the branch**

Run: `git switch -c fix/combined-rating-rounding`

- [ ] **Step 2: Keep the app build from compiling tests and docs**

In `VACalculatorApp.csproj`, inside the first `<PropertyGroup>`, add:

```xml
<DefaultItemExcludes>$(DefaultItemExcludes);VACalculator.Tests\**;docs\**</DefaultItemExcludes>
```

- [ ] **Step 3: Create the test project**

`VACalculator.Tests/VACalculator.Tests.csproj`: SDK `Microsoft.NET.Sdk`, `TargetFramework` `net10.0`, `ImplicitUsings` and `Nullable` enabled, `IsPackable` false. Package references: `Microsoft.NET.Test.Sdk`, `xunit`, `xunit.runner.visualstudio` (current stable versions). Link the class under test:

```xml
<ItemGroup>
  <Compile Include="..\RatingCombiner.cs" Link="RatingCombiner.cs" />
</ItemGroup>
```

Add it to the solution: `dotnet sln VACalculator.sln add VACalculator.Tests/VACalculator.Tests.csproj`

- [ ] **Step 4: Write the failing tests**

`VACalculator.Tests/RatingCombinerTests.cs`, class `RatingCombinerTests`:

```csharp
[Theory]
// 38 CFR 4.25 worked examples
[InlineData(new[] { 60, 40, 20 }, 81)]
[InlineData(new[] { 60, 40 }, 76)]
[InlineData(new[] { 50, 30 }, 65)]
[InlineData(new[] { 40, 20 }, 52)]
// cases the old decimal math got wrong
[InlineData(new[] { 60, 30, 10 }, 75)]
[InlineData(new[] { 90, 40, 10 }, 95)]
[InlineData(new[] { 30, 20, 10, 10 }, 55)]
[InlineData(new[] { 90, 20, 10 }, 93)]
[InlineData(new[] { 90, 30, 20, 10 }, 95)]   // the reviewer's case
// order does not matter
[InlineData(new[] { 10, 60, 30 }, 75)]
[InlineData(new[] { 20, 40, 60 }, 81)]
// edges
[InlineData(new int[0], 0)]
[InlineData(new[] { 70 }, 70)]
[InlineData(new[] { 100 }, 100)]
[InlineData(new[] { 100, 50 }, 100)]
[InlineData(new[] { 90, 90, 90, 90 }, 100)]
[InlineData(new[] { 0, 30 }, 30)]
public void Combine_matches_the_regulation(int[] ratings, int expected)
    => Assert.Equal(expected, RatingCombiner.Combine(ratings));

[Theory]
[InlineData(0, 0)]
[InlineData(52, 50)]
[InlineData(65, 70)]
[InlineData(74, 70)]
[InlineData(75, 80)]
[InlineData(81, 80)]
[InlineData(94, 90)]
[InlineData(95, 100)]
[InlineData(100, 100)]
public void ToFinalRating_rounds_to_nearest_ten_with_fives_up(int combined, int expected)
    => Assert.Equal(expected, RatingCombiner.ToFinalRating(combined));

[Theory]
[InlineData(-10)]
[InlineData(101)]
public void Combine_rejects_ratings_outside_0_to_100(int bad)
    => Assert.Throws<ArgumentOutOfRangeException>(() => RatingCombiner.Combine(new[] { 50, bad }));

[Fact]
public void Twenty_ten_percent_ratings_stay_at_or_below_100()
    => Assert.InRange(RatingCombiner.Combine(Enumerable.Repeat(10, 20)), 0, 100);
```

- [ ] **Step 5: Run the tests and confirm they fail**

Run: `dotnet test VACalculator.Tests`
Expected: build error, `RatingCombiner` does not exist (the linked file is missing).

- [ ] **Step 6: Implement `RatingCombiner.cs`**

Namespace `VACalculatorApp`. `Combine` validates every rating is 0 to 100 (else `ArgumentOutOfRangeException`), sorts descending, and folds with integer arithmetic so there is no floating-point drift:

```csharp
combined = combined + ((100 - combined) * rating + 50) / 100;
```

Start from 0 and cap at 100. `ToFinalRating` uses `Math.Min(100, (combined + 5) / 10 * 10)`.

- [ ] **Step 7: Run the tests and confirm they pass**

Run: `dotnet test VACalculator.Tests`
Expected: all tests pass.

- [ ] **Step 8: Confirm the app still builds**

Run: `dotnet build VACalculatorApp.csproj -f net10.0-android -p:AndroidSdkDirectory=$HOME/Android/Sdk -v q -nologo`
Expected: `Build succeeded`.

- [ ] **Step 9: Commit**

```bash
git add RatingCombiner.cs VACalculator.Tests VACalculatorApp.csproj VACalculator.sln
git commit -m "Add RatingCombiner matching 38 CFR 4.25 step rounding, with tests"
```

---

### Task 2: Check every cell of VA's Table I

**Files:**
- Create: `VACalculator.Tests/TableI.csv`
- Create: `VACalculator.Tests/TableITests.cs`
- Modify: `VACalculator.Tests/VACalculator.Tests.csproj`
- Modify (only if a cell differs): `RatingCombiner.cs`

**Interfaces:**
- Consumes: `RatingCombiner.Combine(IEnumerable<int>)` from Task 1.

- [ ] **Step 1: Transcribe Table I**

Source: 38 CFR 4.25, Table I (https://www.law.cornell.edu/cfr/text/38/4.25, or ecfr.gov if reachable). Save as `VACalculator.Tests/TableI.csv` with header `row,10,20,30,40,50,60,70,80,90` and one line per table row (the table's rows run from 19 to 94). Record the source URL and retrieval date in a `#` comment on the first line.

Copy the CSV to the test output: in the test `.csproj`, `<None Update="TableI.csv" CopyToOutputDirectory="PreserveNewest" />`.

- [ ] **Step 2: Write the tests**

`TableITests.cs`:

```csharp
[Fact]
public void Table_has_every_row_from_19_to_94_and_nine_columns()   // guards the transcription
// Assert: rows are exactly 19..94 with no gaps or repeats; each has 9 values;
// every value is between its row number and 100; values never decrease left to right.

[Theory]
[InlineData(60, 40, 76)]
[InlineData(76, 20, 81)]
[InlineData(50, 30, 65)]
[InlineData(40, 20, 52)]
[InlineData(68, 20, 74)]   // from the 4.26 example
public void Table_contains_the_values_the_regulation_quotes(int row, int column, int expected)

[Fact]
public void Every_cell_matches_RatingCombiner()
// For each row r and column c: Assert.Equal(cell, RatingCombiner.Combine(new[] { r, c })).
// Collect all mismatches and report them together as "r with c: table X, formula Y".
```

- [ ] **Step 3: Run the tests**

Run: `dotnet test VACalculator.Tests`
Expected: all pass. Check specifically that "93 with 30" was read correctly from the source; research notes gave 94 where the formula gives 95.

- [ ] **Step 4: Only if `Every_cell_matches_RatingCombiner` reports mismatches**

First re-check each reported cell against the source; a transcription slip is the likely cause. If the printed table really differs from the formula, add a private lookup of those exact `(row, column) -> value` cells to `RatingCombiner` that `Combine` consults at each step before using the formula, with a comment citing the table. Re-run until green, and list the cells in the commit message.

- [ ] **Step 5: Commit**

```bash
git add VACalculator.Tests RatingCombiner.cs
git commit -m "Verify RatingCombiner against every cell of 38 CFR 4.25 Table I"
```

---

### Task 3: Use `RatingCombiner` in the app and release as 2.1.3

**Files:**
- Modify: `CalculateRate.cs:56-80` (delete `GetRawDisabilityRating` and `CombineDisabilityRatings`)
- Modify: `CalculationViewModel.cs:71-83` and `:224-227`
- Modify: `VACalculatorApp.csproj` (versions)

**Interfaces:**
- Consumes: `RatingCombiner.Combine(IEnumerable<int>)`, `RatingCombiner.ToFinalRating(int)`.

- [ ] **Step 1: Switch the view model**

In `CalculationViewModel.cs`:
- `_unroundedRating` and `UnroundedRating` become `int?`.
- `UnroundedRatingText` becomes `UnroundedRating.HasValue ? $"{UnroundedRating}%" : "--%"`.
- In `UpdateCalculation`, replace the two `CalculateRate` calls with:

```csharp
int combinedValue = RatingCombiner.Combine(percentages);
int combinedRating = RatingCombiner.ToFinalRating(combinedValue);

UnroundedRating = combinedValue;
```

The rest of the method (dependents, `Veteran`, compensation lookup using `combinedRating`) is unchanged.

- [ ] **Step 2: Delete the old math**

Remove `GetRawDisabilityRating` and `CombineDisabilityRatings` from `CalculateRate.cs`. Run `grep -rn "GetRawDisabilityRating\|CombineDisabilityRatings" --include=*.cs --include=*.xaml .` and expect no matches outside `docs/`.

- [ ] **Step 3: Bump the version**

In `VACalculatorApp.csproj`: `ApplicationDisplayVersion` `2.1.3`; all five `<ApplicationVersion>18</ApplicationVersion>` become `19`.

- [ ] **Step 4: Run the tests and build the release APK**

Run: `dotnet test VACalculator.Tests`
Expected: all pass.

Run: `dotnet build VACalculatorApp.csproj -f net10.0-android -c Release -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:AndroidPackageFormat=apk -v q -nologo`
Expected: `Build succeeded`; `obj/Release/net10.0-android/android/AndroidManifest.xml` shows `versionCode="19"` and `versionName="2.1.3"`.

- [ ] **Step 5: Check on the emulator**

Start an emulator (`~/Android/Sdk/emulator/emulator -avd Pixel_9`), then install with
`adb install --no-incremental -r bin/Release/net10.0-android/com.companyname.VADisabilityCalculator-Signed.apk`
(uninstall first if a copy signed with a different key is present). In the app:

| Tap | Running Percentage | VA Combined Rating | Monthly Compensation |
|---|---|---|---|
| 60%, 30%, 10% | 75% | 80% | $2,177.83 |
| Clear, then 10%, 60%, 30% | 75% | 80% | $2,177.83 |
| Clear, then 90%, 20%, 10% | 93% | 90% | $2,447.34 |
| then add 30% | 95% | 100% | $4,080.37 |
| Clear Percentages | --% | --% | $0.00 |
| 50% then remove its chip | --% | --% | $0.00 |

- [ ] **Step 6: Commit**

```bash
git add CalculateRate.cs CalculationViewModel.cs VACalculatorApp.csproj
git commit -m "2.1.3: combine ratings the way 38 CFR 4.25 does (whole number each step)"
```

- [ ] **Step 7: Hand back to the owner**

Report test counts, the emulator table results, and any Table I exceptions. Merging to `main`, pushing, signing with `./publish-android.sh`, and uploading to Play are the owner's steps.
