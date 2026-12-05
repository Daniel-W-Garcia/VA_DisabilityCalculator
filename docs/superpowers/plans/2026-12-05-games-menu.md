# Games Menu Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One "Games" button at the bottom of the calculator opens a Games screen with a card per game; Knight's Tour is the first card.

**Architecture:** A MAUI-free `GameCatalog` lists the games (name, description, route). `GamesPage` renders one card per entry and navigates to the entry's Shell route. `MainPage`'s bottom button navigates to `games`.

**Tech Stack:** .NET 10 MAUI (Android), Shell routes, xUnit (`VACalculator.Tests`).

**Spec:** `docs/superpowers/specs/2026-12-05-games-menu-design.md`

## Global Constraints

- Version stays 2.2, version code 20.
- No change to the Knight's Tour screen.
- Cards: nothing cut off at 200% font on a 360 dp wide phone; readable in dark theme; reachable with TalkBack.
- Back: game -> Games -> calculator.
- Do not commit `.idea/`, `.ollamassist/`, `secrets.json`, `upload-keystore.jks`.

## Review Focus

1. Tapping a card twice quickly: the game opens once, not twice.
2. Returning from a game to Games and tapping the card again: it opens again.
3. A long description at 200% font: the card grows; text wraps rather than truncating.
4. TalkBack: the card is one focusable item that reads the name and description and can be activated.
5. A catalog route that is not registered: the user sees an alert, not a crash.

---

### Task 1: Game catalog

**Files:**
- Create: `GameCatalog.cs`
- Create: `VACalculator.Tests/GameCatalogTests.cs`
- Modify: `VACalculator.Tests/VACalculator.Tests.csproj` (link `..\GameCatalog.cs`)

**Interfaces:**
- Produces: `public sealed record GameInfo(string Name, string Description, string Route)` with `public string SpokenDescription => $"{Name}. {Description}"`; `public static class GameCatalog { public static IReadOnlyList<GameInfo> Games { get; } }`, namespace `VACalculatorApp`.

- [ ] **Step 1: Link the file and write the failing tests** in `GameCatalogTests.cs`:
  - `Knights_Tour_is_listed_with_its_route`: an entry named "Knight's Tour" exists, its route is `knighttour`, its description is "Move the knight to every square exactly once."
  - `Every_game_has_a_name_a_description_and_a_route`: none is null or whitespace.
  - `No_two_games_share_a_name_or_a_route`.
  - `The_spoken_description_is_the_name_then_the_description`: "Knight's Tour. Move the knight to every square exactly once."
- [ ] **Step 2: Run** `dotnet test VACalculator.Tests -v q -nologo`. Expected: build fails, `GameCatalog` not found.
- [ ] **Step 3: Implement `GameCatalog.cs`** with the one entry.
- [ ] **Step 4: Run** the tests. Expected: 90 passing.
- [ ] **Step 5: Commit** "Add the game catalog with tests".

### Task 2: Games screen and the Games button

**Files:**
- Create: `GamesPage.xaml`, `GamesPage.xaml.cs`
- Modify: `AppShell.xaml.cs` (register route `games`), `MainPage.xaml` (button text "Games", handler `GoToGames_OnClicked`), `MainPage.xaml.cs` (handler navigates to `games`), `README.md` (mention the Games screen where Knight's Tour is described)

**Interfaces:**
- Consumes: `GameCatalog.Games`, `GameInfo`.

- [ ] **Step 1: `GamesPage`**, title "Games": `ScrollView` > `VerticalStackLayout` with `BindableLayout.ItemsSource="{x:Static local:GameCatalog.Games}"`. Each item is a `Frame` with the same attributes as the calculator's cards (`BorderColor="LightGray" CornerRadius="8" Padding="15" HasShadow="True"`) holding the name (FontSize 20, bold) and the description (FontSize 16, word wrap), with a `TapGestureRecognizer` whose parameter is the `GameInfo`, `SemanticProperties.Description` bound to `SpokenDescription` and `SemanticProperties.Hint="Opens the game"`. The handler ignores taps while a navigation is in progress (reset in `OnAppearing`), calls `Shell.Current.GoToAsync(game.Route)` and shows an alert if that throws.
- [ ] **Step 2: Wire it up**: route `games` in `AppShell`; the calculator's bottom button reads "Games" and goes to `games`.
- [ ] **Step 3: Build and install** the Release APK on the Pixel_9 emulator. Expected: build succeeds, versionCode 20, versionName 2.2.
- [ ] **Step 4: Check on the emulator**: calculator bottom button reads "Games"; tap -> Games screen with one card; tap card -> Knight's Tour; back -> Games; card opens again; back twice -> calculator with its ratings intact; double tap on the card opens one game page (one back returns to Games); dark theme screenshot; 360 dp at 200% font screenshot with nothing cut off; the card's accessibility node carries the spoken description and is clickable; 0 fatal exceptions. Restore emulator settings.
- [ ] **Step 5: Run** `dotnet test VACalculator.Tests -v q -nologo`. Expected: 90 passing.
- [ ] **Step 6: Commit** "Add a Games screen; the calculator's bottom button opens it".
