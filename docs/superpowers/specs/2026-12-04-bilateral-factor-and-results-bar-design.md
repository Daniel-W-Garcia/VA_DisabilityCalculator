# Bilateral factor and a results bar that stays on screen (v2.2)

Status: approved 2026-12-04
Date: 2026-12-04

## Why

Two things from Play reviews:

- Reviewers asked for the bilateral factor. VA adds it when both arms, both legs
  or paired skeletal muscles are affected (38 CFR 4.26). Without it the app shows
  a lower rating than VA for those veterans.
- The percentages and the monthly amount are at the bottom of the main screen.
  On most phones they are off screen while ratings are being added.

The owner's rule for the calculator: it should work exactly as VA does.

## Goals

- Ratings marked bilateral are combined the way 38 CFR 4.26 says, including the
  2023 exception in paragraph (d).
- The combined value, the VA rating and the monthly amount are visible at all
  times, without scrolling.
- The screen says when the bilateral factor was applied and what it added.
- The bilateral math is covered by tests built from the regulation.

## Not in this change

- Games menu and new games. Next projects. The Knight's Tour button stays as it
  is until then.
- Choosing a limb for each rating (see Approaches).
- Compensation rates and dependents logic.
- Release. Version 2.2 is built and merged but not published until the owner
  says the rollout is complete.

## What would make this a failure

- A rating set, marked as VA would treat it, where the app's combined value or
  final rating differs from 38 CFR 4.25 and 4.26.
- The factor being applied when only one rating is marked.
- The results bar scrolling away, or its numbers being cut off on a small phone.
- Existing behavior changing for a user who never marks anything bilateral.

## The rule (38 CFR 4.26, text from govinfo.gov, CFR 2025 edition)

- The ratings for the bilateral disabilities "will be combined as usual, and
  10 percent of this value will be added (i.e., not combined) before proceeding
  with further combinations".
- The result "will be treated as one disability for the purpose of arranging in
  order of severity and for all further combinations".
- Regulation's example: 60, 20, and bilateral 10 and 10. The two 10s combine to
  19; plus 1.9 is 20.9, used as 21. Order of severity 60, 21, 20. 60 with 21 is
  68; 68 with 20 is 74; final rating 70%.
- (b) Both arms and both legs affected: all of those ratings go into one group,
  combined in order of severity, with one 10 percent addition.
- (c) The factor applies only with a compensable disability (10% or more) on
  each side of a pair.
- (d) Where the combined evaluation would be higher with one or more bilateral
  disabilities left out of the factor calculation, they are left out and
  combined separately, "to achieve the combined evaluation most favorable to
  the veteran".

How VA applies it, from VA's own documents:

- **Rounding.** The value after the addition is rounded to the nearest whole
  number before anything else is combined. Federal Register, 88 FR 22915
  (2023): "resulting in 20.9. This is rounded to 21 (the nearest whole number)
  and combined with 93 percent." Board of Veterans' Appeals decisions show the
  same: 36 + 3.6 = 39.6, used as 40; 27 + 2.7 = 29.7, used as 30; 41 + 4.1 =
  45.1, used as 45; 48 + 4.8 = 52.8 for both hands and both feet in one group.
- **Paragraph (d) is not all-or-nothing.** VA's manual (M21-1 V.iv.1.C.4.b):
  "the regulation allows one or more bilateral disabilities to be removed from
  the bilateral factor calculation and combined separately to achieve the
  higher evaluation. The bilateral factor will still be applied to the
  bilateral disability or disabilities that are not excluded". VA's rating
  system makes that choice automatically.
- **Federal Register examples for (d):** 93 with bilateral 10 and 10 is 94 with
  the factor and 95 without, so 95 is used. 92 with bilateral 20 and 10 is 94
  with the factor (31) and 95 without, so 95 is used.
- **VA.gov's own calculator does not do the bilateral factor.** It only shows a
  note that disabilities on both sides of the body may raise the rating. So
  there is no VA calculator to compare against; the regulation and VA's worked
  examples are the reference.

## Constraints

- .NET 10 MAUI, Android, Syncfusion Toolkit chips (`SfChipGroup`, 1.0.4).
- The math stays in `RatingCombiner.cs`, with no MAUI or database dependencies,
  tested from `VACalculator.Tests`.
- The results bar must show all three values, with nothing cut off, on a
  360 dp wide phone at Android's largest font size (200%), including the text
  "Rate not available". It may use more than one row at large sizes.

## Approaches considered

**How the user says a rating is bilateral**

1. **Tap a rating chip to mark it bilateral.** All marked ratings form one
   group. This matches paragraph (b), which puts arms and legs in one group
   with one addition. The user decides which ratings qualify; the help text
   explains what VA counts as bilateral. One extra tap, only for people who
   need it.
2. **Pick a limb for every rating** (left arm, right arm, left leg, right leg,
   other) and let the app work out the pairs. Guides the user more, but adds a
   step to every rating for every user and a larger screen.
3. **A second row of rating buttons for bilateral ratings.** Doubles the
   buttons on a screen that is already too tall.

**Chosen: 1.** The owner approved it from the screen sketch on 2026-12-04.

**Where the results go**

1. **A bar fixed above the scrolling area.** Always visible.
2. Move the Results card to the top of the scrolling column. Still scrolls away
   on small phones while working in the dependents section.

**Chosen: 1**, approved from the same sketch.

## Design

### Math: `RatingCombiner.cs`

New method, alongside `Combine` and `ToFinalRating`:

`CombineWithBilateral(IEnumerable<int> ratings, IEnumerable<int> bilateralRatings) -> BilateralResult`

`BilateralResult` carries: the combined value (whole number), whether the
factor was applied, the bilateral group's combined value before the addition
(19), the value after it (21), and the ratings that were kept in the group.

Rules:

- Fewer than two bilateral ratings of 10 or more: no factor. Everything is
  combined as ordinary ratings and the result equals `Combine` of all of them.
- Otherwise the group value is `Combine(group)` plus 10 percent of it, rounded
  to the nearest whole number (halves up), capped at 100. It then takes its
  place among the other ratings in order of severity and `Combine` runs as
  usual.
- Paragraph (d) is about the final rating ("combined evaluation"), not the
  combined value. Start with every bilateral rating in the group. Only if some
  other way gives a higher final rating (the multiple of 10) is it used. The
  other ways are: keeping at least two bilateral ratings in the group and
  combining the rest as ordinary ratings, or keeping none in the group. Among
  ways that reach the highest final rating, prefer the one that keeps the most
  ratings in the group, then the one with the highest combined value.
  Example: 40 with bilateral 30, 10, 10 is 68 with all three in the group and
  69 with only 30 and 10 in it. Both are 70%, so the app shows 68.
- With no bilateral ratings the method returns exactly what `Combine` returns
  today.

### Model and view model

- `Percentages` gains `IsBilateral`. Its chip text becomes `20% B` when marked.
- `CalculationViewModel` gains a command that flips `IsBilateral` on a rating
  and recalculates, and two read-only texts for the screen: the bilateral line
  and its visibility.
- `UpdateCalculation` calls `CombineWithBilateral`. `CombinedValue`, the final
  rating and the compensation lookup work as they do now.

### Screen: `MainPage.xaml`

```
┌────────────────────────────────┐
│   74%       70%     $1,873.55  │  results bar, fixed
│ combined  VA rating   monthly  │
├────────────────────────────────┤
│ Add Disability Percentages     │  scrolls
│ [10] [20] [30] [40] [50]       │
│ [60] [70] [80] [90] [100]      │
│ Tap a rating to mark it        │
│ bilateral                      │
│ (60 ×) (20 ×) (10 B ×) (10 B ×)│
│ Bilateral factor: 19 + 1.9 = 21│
│ [Clear Percentages]        (?) │
│                                │
│ Dependent Information          │
│ ...unchanged...                │
│ [Knight's Tour Game]           │
└────────────────────────────────┘
```

- The page becomes two rows: the results bar, then the existing `ScrollView`.
- The Results card is removed from the scrolling column. Its disclaimer "!"
  button moves into the results bar.
- Ratings card first, Dependent Information second.
- Tapping a chip marks or unmarks it as bilateral. The "×" still removes it. A
  marked chip looks different from an unmarked one in both light and dark
  theme.
- Under the chips, one line:
  - nothing, when no rating is marked;
  - "Mark at least two ratings to apply the bilateral factor", with one marked;
  - "Bilateral factor: 19 + 1.9 = 21", when applied;
  - "Bilateral factor not applied: your rating is higher without it", when
    paragraph (d) leaves every marked rating out;
  - when paragraph (d) leaves only some out, the line shows the factor for the
    ratings kept in the group and says that the others were combined
    separately because that gives a higher rating.
- The "?" help popup gains a short bilateral section: what VA counts as
  bilateral (both arms, both legs, paired skeletal muscles, 10% or more on each
  side), and how the 10 percent is added.

### Tests: `VACalculator.Tests`

- The regulation's example: 60, 20, bilateral 10 and 10 gives 74, final 70.
- The group value is placed by severity: bilateral 21 sits between 60 and 20.
- One marked rating gives the same result as none marked.
- Marked ratings entered in any order give the same result.
- Paragraph (b): bilateral 20, 20, 10, 10 form one group: 48, then 53.
- Group values from VA decisions: 20 and 20 give 40; 10, 10, 10 give 30; five
  10s give 45; 20 and 10 give 31.
- Paragraph (d), Federal Register examples: 93 with bilateral 10 and 10 gives
  95; 92 with bilateral 20 and 10 gives 95.
- Paragraph (d), leaving out only some: 40, 20 with bilateral 30, 10, 10 gives
  75 by keeping 30 and 10 in the group (74 with all three in the group, 72 with none).
- A single rating is never given the factor on its own: 60, 20 with bilateral
  10 and 10 stays 74, the regulation's answer.
- Paragraph (d) does nothing when the final rating would not rise: 40 with
  bilateral 30, 10, 10 gives 68, not 69.
- Halves: a group value of 55 becomes 61 (55 + 5.5 = 60.5).
- A group value that would pass 100 is capped.
- No marked ratings: identical to `Combine` for every existing test case.

### Version

2.2, version code 20.

## Decisions made without the owner

These are Claude's calls. Each can be changed.

- **Paragraph (d) is triggered by the final rating, not the combined value.**
  The regulation says "combined evaluation", which is VA's term for the final
  rating, and the Federal Register describes it as checking whether a higher
  rating "can be achieved". The other reading changes only the displayed
  combined value, never the rating or the amount.
- **A half rounds up** when the 10 percent is added (60.5 becomes 61). No VA
  example lands exactly on a half. VA's general rule, in the same Federal
  Register notice, is "decimals of .5 or higher are adjusted upward". It
  changes the final rating in about 120 of 504,075 rating sets checked.
- **Paragraph (d) never leaves a single rating in the group.** The manual's
  wording ("disability or disabilities that are not excluded") could be read
  as allowing it, but that reading turns the regulation's own example (60, 20,
  bilateral 10 and 10, final 70%) into 80%, so it is wrong.
- **The app cannot check that the ratings kept in the group cover both sides.**
  It does not know which limb a rating belongs to. When paragraph (d) keeps
  only some marked ratings in the group, the app assumes they still form a
  pair. Leaving out only some changes the final rating in about 350 of 504,075
  sets checked.
- **Ratings of 0 marked bilateral are ignored** for the factor (paragraph (c)).
  The app has no 0% button, so this only guards the math.

## Left to the builder

- How a marked chip looks, and the exact wording of the hint, the bilateral
  line and the help text.
- How the results bar lays out its three values at large font sizes.
- Whether marking uses the chip group's selection or a tap handler on the chip.
