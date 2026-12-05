# Bilateral Factor and Fixed Results Bar Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Ratings marked bilateral are combined as 38 CFR 4.26 says, and the combined value, VA rating and monthly amount stay on screen in a fixed bar (version 2.2).

**Architecture:** The bilateral math and the text that describes it live in two MAUI-free files (`RatingCombiner.cs`, `BilateralSummary.cs`) that the test project compiles by linking. The view model calls them; `MainPage.xaml` becomes a fixed results bar above the existing scrolling column.

**Tech Stack:** .NET 10 MAUI (net10.0-android), Syncfusion.Maui.Toolkit 1.0.4 chips, xUnit 2.9.3 (`VACalculator.Tests`, plain net10.0).

**Spec:** `docs/superpowers/specs/2026-12-04-bilateral-factor-and-results-bar-design.md`

## Global Constraints

- Branch `feature/bilateral-and-results-bar`. Do not merge, push, sign or publish.
- The math has no MAUI or database dependencies and is tested from `VACalculator.Tests` (`dotnet test VACalculator.Tests`).
- With no rating marked bilateral, every existing test passes unchanged and the screen's numbers are what 2.1.3 shows.
- The factor is never applied with fewer than two marked ratings of 10 or more.
- The results bar shows all three values with nothing cut off on a 360 dp wide phone at 200% font size, including "Rate not available".
- The Knight's Tour button stays. Dependents logic and compensation rates are unchanged.
- Version 2.2, version code 20 (the lines in `VACalculatorApp.csproj` that are 19 today; leave the 14s).
- App build: `dotnet build VACalculatorApp.csproj -f net10.0-android -c Release -v q -nologo -p:AndroidSdkDirectory=$HOME/Android/Sdk -p:AndroidPackageFormat=apk`. Install with `adb install --no-incremental -r`.
- Commit messages end with `Co-Authored-By: Claude Fable 5.2 <noreply@anthropic.com>`. Never commit `.idea/`, `.ollamassist/`, `secrets.json` or the keystore.

## Review Focus

1. Many marked ratings (20 or more chips): the paragraph (d) search must not freeze the screen. Expect an immediate answer. Test in Task 1.
2. A marked 100% rating, or a group whose value passes 100: capped at 100, no exception. Test in Task 1.
3. Removing a marked chip so that one marked rating remains: the factor is dropped and the "mark at least two" hint appears. On-device check in Task 3.
4. Clear Percentages with ratings marked: bar returns to `--%`, `--%`, `$0.00` and the bilateral line disappears. On-device check in Task 3.
5. 200% font on a 360 dp wide screen, with "Rate not available" showing: nothing cut off. On-device check in Task 4.

---

### Task 1: Bilateral math

**Files:**
- Modify: `RatingCombiner.cs`
- Create: `VACalculator.Tests/BilateralTests.cs`

**Interfaces:**
- Consumes: `RatingCombiner.Combine(IEnumerable<int>) -> int`, `RatingCombiner.ToFinalRating(int) -> int`, `RatingCombiner.IsValidRating(int) -> bool`.
- Produces, in namespace `VACalculatorApp`, file `RatingCombiner.cs`:
  - `public sealed record BilateralResult(int Combined, bool FactorApplied, int GroupCombined, int GroupWithFactor, IReadOnlyList<int> InGroup, IReadOnlyList<int> LeftOut);`
    - `Combined`: the combined value (whole number, 0 to 100).
    - `GroupCombined` / `GroupWithFactor`: the group's value before and after the 10 percent (19 and 21); both 0 when the factor is not applied.
    - `InGroup`: bilateral ratings kept in the factor calculation, highest first; empty when not applied.
    - `LeftOut`: bilateral ratings of 10 or more that paragraph (d) combined separately, highest first; empty otherwise.
  - `public static BilateralResult CombineWithBilateral(IEnumerable<int> otherRatings, IEnumerable<int> bilateralRatings)` on `RatingCombiner`.

- [ ] **Step 1: Write the failing tests** in `VACalculator.Tests/BilateralTests.cs` (`[Theory]` where the shape repeats). `B(...)` below means the bilateral argument.

| Test | Call | Expected |
|---|---|---|
| Regulation example | `([60,20], B[10,10])` | Combined 74, FactorApplied, GroupCombined 19, GroupWithFactor 21, InGroup [10,10], LeftOut [] ; `ToFinalRating` 70 |
| Group placed by severity | `([30], B[20,20])` | 58 (40 first, then 30) |
| Group values from VA decisions | `([], B[20,20])` 40; `([], B[10,10,10])` 30; `([], B[10,10,10,10,10])` 45; `([], B[20,10])` 31 | Combined and GroupWithFactor equal the value |
| Paragraph (b), one group | `([], B[20,20,10,10])` | GroupCombined 48, GroupWithFactor 53 |
| One marked rating | `([60,20], B[10])` | Combined 71, FactorApplied false, InGroup [], LeftOut [] |
| Nothing marked equals `Combine` | for each of `[60,40,20]`, `[90,20,10,30]`, `[]`, `[100,50]` | `Combined == RatingCombiner.Combine(ratings)`, FactorApplied false |
| Order does not matter | `([20,60], B[10,10])`, `([60,20], B[10,10])`; `([40,20], B[10,30,10])`, `([20,40], B[10,10,30])` | same result within each pair |
| (d) Federal Register 1 | `([93], B[10,10])` | Combined 95, FactorApplied false, LeftOut [10,10] |
| (d) Federal Register 2 | `([92], B[20,10])` | Combined 95, FactorApplied false, LeftOut [20,10] |
| (d) leaves out only some | `([40,20], B[30,10,10])` | Combined 75, FactorApplied, InGroup [30,10], LeftOut [10], GroupCombined 37, GroupWithFactor 41 |
| (d) does nothing when the final rating would not rise | `([40], B[30,10,10])` | Combined 68, InGroup [30,10,10], LeftOut [], GroupCombined 43, GroupWithFactor 47 |
| A single rating never gets the factor alone | `([60,20], B[10,10])` | Combined 74 (not 75) |
| Halves round up | `([10], B[50,10])` | GroupCombined 55, GroupWithFactor 61, Combined 65 |
| Cap | `([], B[90,90])` | GroupCombined 99, GroupWithFactor 100, Combined 100; `([], B[100,100])` Combined 100 |
| Zero rating marked is ignored for the factor | `([50], B[10,0])` | Combined 55, FactorApplied false |
| Many marked ratings answer at once | `([], B` twenty-four 10s `)` | Combined 100, FactorApplied; the call returns in under one second (`Stopwatch`) |
| Out of range | `([50], B[110])`, `([-10], B[10,10])` | `ArgumentOutOfRangeException` |

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test VACalculator.Tests -v q -nologo`
Expected: build error, `CombineWithBilateral` / `BilateralResult` not defined.

- [ ] **Step 3: Implement `BilateralResult` and `CombineWithBilateral` in `RatingCombiner.cs`**

Rules (spec, "Math"):
- Validate every rating with `IsValidRating`; throw `ArgumentOutOfRangeException` otherwise.
- Eligible = bilateral ratings of 10 or more. Bilateral ratings below 10 are combined as ordinary ratings.
- Fewer than two eligible: `Combined = Combine(all ratings)`, factor not applied, `InGroup` and `LeftOut` empty.
- Group value: `g = Combine(group)`; with factor `min((g * 11 + 5) / 10, 100)` in integer arithmetic (10 percent added, halves up, capped).
- Baseline: all eligible in the group. A different arrangement is used only if its `ToFinalRating` is strictly higher than the baseline's. The other arrangements: any sub-multiset of the eligible ratings with at least two in the group (the rest combined as ordinary ratings), or none in the group. Among arrangements reaching the highest final rating: most ratings in the group, then highest combined value.
- Enumerate distinct sub-multisets (counts per distinct rating value), not all 2^n subsets, so many equal chips stay cheap.

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test VACalculator.Tests -v q -nologo`
Expected: `Passed!`, 0 failed, all 52 earlier tests still passing.

- [ ] **Step 5: Commit**

```bash
git add RatingCombiner.cs VACalculator.Tests/BilateralTests.cs
git commit -m "Add bilateral factor math (38 CFR 4.26) with tests"
```

---

### Task 2: The line of text that explains the bilateral factor

**Files:**
- Create: `BilateralSummary.cs`
- Create: `VACalculator.Tests/BilateralSummaryTests.cs`
- Modify: `VACalculator.Tests/VACalculator.Tests.csproj` (link `..\BilateralSummary.cs`)

**Interfaces:**
- Consumes: `BilateralResult`, `RatingCombiner.CombineWithBilateral` (Task 1).
- Produces: `public static class BilateralSummary { public static string Describe(BilateralResult result, int markedCount); }` in namespace `VACalculatorApp`. `markedCount` is how many ratings the user has marked. Returns `""` when there is nothing to say.

- [ ] **Step 1: Write the failing tests** (results come from `CombineWithBilateral`, so the two stay in step)

| Situation | Call | Expected text |
|---|---|---|
| Nothing marked | `Describe(CombineWithBilateral([60,30], []), 0)` | `""` |
| One marked | `Describe(CombineWithBilateral([60,20], [10]), 1)` | `"Mark at least two ratings to apply the bilateral factor"` |
| Applied | `Describe(CombineWithBilateral([60,20], [10,10]), 2)` | `"Bilateral factor: 19 + 1.9 = 21"` |
| Applied, group value ends in 5 | `Describe(CombineWithBilateral([], [30,30,20,10]), 4)` | `"Bilateral factor: 65 + 6.5 = 72"` |
| Applied, whole number added | `Describe(CombineWithBilateral([], [50,20]), 2)` | `"Bilateral factor: 60 + 6 = 66"` |
| (d) left some out | `Describe(CombineWithBilateral([40,20], [30,10,10]), 3)` | `"Bilateral factor: 37 + 3.7 = 41. Combined separately because that gives a higher rating: 10%"` |
| (d) left all out | `Describe(CombineWithBilateral([93], [10,10]), 2)` | `"Bilateral factor not applied: your rating is higher without it"` |
| Decimal separator | same as "Applied", run with `CultureInfo.CurrentCulture = de-DE` | still `"19 + 1.9 = 21"` |

- [ ] **Step 2: Run to verify they fail**

Run: `dotnet test VACalculator.Tests -v q -nologo`
Expected: build error, `BilateralSummary` not defined.

- [ ] **Step 3: Implement `BilateralSummary.Describe`** in `BilateralSummary.cs`. The amount added is `GroupCombined / 10m` formatted `0.#` with `CultureInfo.InvariantCulture`. Several left-out ratings are listed highest first, comma separated (`20%, 10%`).

- [ ] **Step 4: Run to verify they pass**

Run: `dotnet test VACalculator.Tests -v q -nologo`
Expected: `Passed!`, 0 failed.

- [ ] **Step 5: Commit**

```bash
git add BilateralSummary.cs VACalculator.Tests/BilateralSummaryTests.cs VACalculator.Tests/VACalculator.Tests.csproj
git commit -m "Add the bilateral factor summary line with tests"
```

---

### Task 3: Mark a rating bilateral on screen

**Files:**
- Modify: `Percentages.cs` (the file holding `class Percentages`), `CalculationViewModel.cs`, `MainPage.xaml`, `MainPage.xaml.cs`

**Interfaces:**
- Consumes: `RatingCombiner.CombineWithBilateral`, `BilateralSummary.Describe`.
- Produces:
  - `Percentages.IsBilateral` (bool, raises `PropertyChanged`); `Display` is `"20% B"` when marked, `"20%"` otherwise.
  - `CalculationViewModel.ToggleBilateral(Percentages rating)`: flips the mark and recalculates.
  - `CalculationViewModel.BilateralLine` (string) and `HasBilateralLine` (bool), raised on every recalculation.

- [ ] **Step 1: Model and view model.** `UpdateCalculation` splits `Percents` into marked and unmarked values, calls `CombineWithBilateral`, uses `result.Combined` where `combinedValue` is used today, and sets `BilateralLine = BilateralSummary.Describe(result, markedCount)`. With no ratings the line is empty.

- [ ] **Step 2: Screen.** In the ratings card of `MainPage.xaml`: a hint under "Selected Ratings:" ("Tap a rating to mark it bilateral"), tapping a chip calls `ToggleBilateral` (the "×" still removes), a marked chip looks different from an unmarked one in light and dark theme, and a label bound to `BilateralLine` / `HasBilateralLine` under the chips. Add a bilateral section to the "?" popup: what VA counts as bilateral (both arms, both legs or paired skeletal muscles, 10% or more on each side) and that the marked ratings are combined, 10 percent of that is added, and the result counts as one rating.

- [ ] **Step 3: Build and install**

Run the app build from Global Constraints. Expected: `Build succeeded.`, `0 Error(s)`. Install on the Pixel_9 emulator.

- [ ] **Step 4: Verify on the emulator** (read values with `uiautomator dump`; screenshot the chips)

| Do | Expect |
|---|---|
| Add 30, 30; nothing marked | 51% / 50% and no bilateral line |
| Mark one 30 | 51% / 50%, "Mark at least two ratings to apply the bilateral factor", chip reads "30% B" |
| Mark the other 30 | 56% / 60%, "Bilateral factor: 51 + 5.1 = 56", amount rises to the 60% rate |
| Remove one marked chip with "×" | 30% / 30%, the "mark at least two" hint |
| Clear, then add 60, 20, 10, 10 and mark both 10s | 74% / 70%, "Bilateral factor: 19 + 1.9 = 21" (the regulation's example) |
| Clear Percentages | --% / --% / $0.00, no bilateral line |
| Add 90, 30, 10, 10 and mark both 10s | 95% / 100%, "Bilateral factor not applied: your rating is higher without it" |
| Unmark by tapping a marked chip | chip reads "10%" again |
| Open "?" | bilateral section present |
| `logcat` | no `FATAL EXCEPTION` |

- [ ] **Step 5: Commit**

```bash
git add Percentages.cs CalculationViewModel.cs MainPage.xaml MainPage.xaml.cs
git commit -m "Let the user mark ratings bilateral and show the factor"
```

---

### Task 4: Fixed results bar, version 2.2

**Files:**
- Modify: `MainPage.xaml`, `VACalculatorApp.csproj`, `README.md`

**Interfaces:**
- Consumes: the existing bindings `CombinedValueText`, `CombinedRatingText`, `CompensationText`, and the `DisclaimerPopup` / `VADisclaimerButton_OnClicked` handler.
- Produces: nothing later tasks use.

- [ ] **Step 1: Layout.** The page root becomes a two-row grid: row 0 the results bar, row 1 the existing `ScrollView`. The bar shows the combined value, the VA rating and the monthly amount, each with a short caption, plus the disclaimer "!" button. Remove the Results card from the scrolling column. Order in the scrolling column: ratings card, Dependent Information card, Knight's Tour button. The bar may wrap onto more rows at large font sizes; it must never cut text off. Colours follow light and dark theme.

- [ ] **Step 2: Version and README.** `ApplicationDisplayVersion` 2.2; every `ApplicationVersion` that is 19 becomes 20. README: add the bilateral factor to Features and How It Works (38 CFR 4.26).

- [ ] **Step 3: Build, install, verify on the emulator**

| Do | Expect |
|---|---|
| Fresh launch | bar shows --% / --% / $0.00 at the top; ratings card directly under it |
| Add 60, 30, 10; scroll to the bottom of the page | bar still visible, 75% / 80% / $2,177.83 |
| Set Married on, 1 child under 18 | amount changes; bar still visible |
| "!" in the bar | disclaimer popup opens |
| Dark theme (`adb shell cmd uimode night yes`) | bar and marked chips readable; screenshot |
| `adb shell wm density 480` (360 dp wide) and `adb shell settings put system font_scale 2.0`, relaunch | all three values fully visible; screenshot |
| Same settings with the rates database blocked (debuggable build, `run-as` trick from the 2.1.3 work) | "Rate not available" fully visible |
| Knight's Tour button | opens the game; back returns |
| `aapt2 dump badging` on the APK | versionCode 20, versionName 2.2 |

Restore the emulator afterwards: `wm density reset`, `font_scale 1.0`, `uimode night no`.

- [ ] **Step 4: Run all tests**

Run: `dotnet test VACalculator.Tests -v q -nologo`
Expected: `Passed!`, 0 failed.

- [ ] **Step 5: Commit**

```bash
git add MainPage.xaml VACalculatorApp.csproj README.md
git commit -m "2.2: results bar stays on screen; bilateral factor in README"
```
