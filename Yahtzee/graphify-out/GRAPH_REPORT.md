# Graph Report - Yahtzee  (2026-11-11)

## Corpus Check
- 55 files · ~62,545 words
- Verdict: corpus is large enough that graph structure adds value.
- Unclassified: 12 file(s) not represented in the graph (top: .ttf 4, .plist 3, .xml 2)

## Summary
- 462 nodes · 729 edges · 26 communities (20 shown, 6 thin omitted)
- Extraction: 95% EXTRACTED · 5% INFERRED · 0% AMBIGUOUS · INFERRED: 37 edges (avg confidence: 0.87)
- Token cost: 154,901 input · 0 output

## Community Hubs (Navigation)
- Namespaces and Usings
- Scoring Rules and Tests
- Project Rules and Lessons
- App Bootstrap and Platforms
- Persistence and Repositories
- Game Page Model Logic
- Game Page Bindings
- Build Targets and Packages
- Scorecard Row Model
- Shell and Theme Switch
- Conventions and Error Handling
- Score History Page
- Home Page
- Global Styles
- End Game Dialog
- Windows Host
- App Styles
- Android Emulator Troubleshooting
- Yahtzee Logo Art
- Raw Assets
- App Icon Background
- App Icon Foreground
- Splash Screen Art
- Color Palette
- Tap Target Gotcha

## God Nodes (most connected - your core abstractions)
1. `GamePageModel` - 49 edges
2. `ContentPage` - 24 edges
3. `ScoringCategory` - 23 edges
4. `ScoreCategory` - 22 edges
5. `PLAN.md work items` - 19 edges
6. `ScoringRulesTests` - 17 edges
7. `GameState` - 16 edges
8. `ScoringRules` - 15 edges
9. `GameResult` - 12 edges
10. `MainPageModel` - 12 edges

## Surprising Connections (you probably didn't know these)
- `M3 Turn and roll state machine` --references--> `GamePageModel`  [INFERRED]
  PLAN.md → Yahtzee/PageModels/GamePageModel.cs
- `M5 End of game (end-game card, top-10 score history)` --references--> `GameResult`  [INFERRED]
  PLAN.md → Yahtzee/Models/GameResult.cs
- `Rows preview their value (Preview folded into DisplayScore)` --references--> `ScoreCategory`  [INFERRED]
  KNOWLEDGE.md → Yahtzee/Models/ScoreCategory.cs
- `Invariant: Scoring/ stays free of MAUI types` --references--> `ScoringRules`  [INFERRED]
  AGENTS.md → Yahtzee/Scoring/ScoringRules.cs
- `Invariant: DatabaseInitializationService.InitializeAsync called synchronously at startup` --references--> `DatabaseInitializationService`  [EXTRACTED]
  AGENTS.md → Yahtzee/Data/DatabaseInitializationService.cs

## Import Cycles
- None detected.

## Hyperedges (group relationships)
- **Scoring test isolation (pure Scoring/, glob-compiled tests, no MAUI)** — agents_invariant_scoring_maui_free, agents_test_glob_include, plan_decision_scoring_pure_logic, yahtzee_scoring_scoringrules_yahtzee_scoring_scoringrules [INFERRED 0.95]
- **Single-row GameState persistence model** — agents_invariant_gamestate_singleton, plan_decision_persistence_single_row, plan_decision_new_game_deletes_row, plan_m4_persistence_resume, yahtzee_models_gamestate_yahtzee_models_gamestate [INFERRED 0.85]
- **Android emulator/deploy troubleshooting** — knowledge_emulator_wait_hang, knowledge_adb_server, knowledge_arm_avd_cannot_boot, knowledge_hypervisor_red_herring, knowledge_fast_deployment_stale_apk [EXTRACTED 1.00]

## Communities (26 total, 6 thin omitted)

### Community 0 - "Namespaces and Usings"
Cohesion: 0.06
Nodes (16): Yahtzee.Data, Yahtzee.PageModels, Yahtzee.Data.Repositories, Yahtzee.Models, Yahtzee.Scoring, Yahtzee.Pages, Yahtzee.Tests, Fonts (+8 more)

### Community 1 - "Scoring Rules and Tests"
Cohesion: 0.09
Nodes (17): M2 Scoring rules, ScoringCategory, Chance, Fives, FourOfAKind, Fours, FullHouse, LargeStraight (+9 more)

### Community 2 - "Project Rules and Lessons"
Cohesion: 0.06
Nodes (28): AGENTS.md project rules, Build and run commands (Windows fast loop, name the csproj with -f), Definition of done (build, run UI, test scoring, tick PLAN), Project Tracker sample (origin, deleted), MauiXamlInflator=SourceGen, Test project glob include ..\Yahtzee\Scoring\*.cs, Die faces U+2680-U+2685 render via fallback fonts, Fast Deployment: adb install of Debug APK runs stale assemblies (+20 more)

### Community 3 - "App Bootstrap and Platforms"
Cohesion: 0.06
Nodes (9): Yahtzee, Application, App, MainActivity, MainApplication, AppDelegate, Program, AppDelegate (+1 more)

### Community 4 - "Persistence and Repositories"
Cohesion: 0.09
Nodes (15): M4 Persistence and resume, M5 End of game (end-game card, top-10 score history), GameStateRepository, Connection, ResultRepository, Connection, SqliteService, GameResult (+7 more)

### Community 5 - "Game Page Model Logic"
Cohesion: 0.08
Nodes (15): DataTemplate binding context is the item; reach page model via RelativeSource AncestorType, GamePageModel, CanPlayAgain, CanRoll, Dice, GrandTotal, HasRolled, IsFirstRollAvailable (+7 more)

### Community 6 - "Game Page Bindings"
Cohesion: 0.06
Nodes (27): ., Description, Dice, DisplayScore, Glyph, IsDerived, IsFirstRollAvailable, IsHeld (+19 more)

### Community 7 - "Build Targets and Packages"
Cohesion: 0.08
Nodes (23): net10.0, net10.0-android, net10.0-ios, net10.0-maccatalyst, net10.0-windows10.0.19041.0, $(TargetFrameworks), CommunityToolkit.Maui (12.3.0), CommunityToolkit.Mvvm (8.3.2) (+15 more)

### Community 8 - "Scorecard Row Model"
Cohesion: 0.09
Nodes (18): IsSpent semantic flag (HasScore && !IsDerived), Derived properties need NotifyPropertyChangedFor, Rows preview their value (Preview folded into DisplayScore), M1 Bindings contract, Die, Description, Glyph, ScoreCategory (+10 more)

### Community 9 - "Shell and Theme Switch"
Cohesion: 0.13
Nodes (4): SfSegmentedControl, Shell, ThemeSegmentedControl, AppShell

### Community 10 - "Conventions and Error Handling"
Cohesion: 0.17
Nodes (5): Repo-root .editorconfig (analyzer severity = warning), Registrations in MauiProgram.cs via AddTransientWithShellRoute, Yahtzee.Services, IErrorHandler, ModalErrorHandler

### Community 11 - "Score History Page"
Cohesion: 0.18
Nodes (10): FinishedAtDisplay, ID, Results, Score, ContentPage, ScoreHistoryRoot, AppearingCommand, BindingContext (+2 more)

### Community 12 - "Home Page"
Cohesion: 0.20
Nodes (9): ExitCommand, NewGameCommand, ResumeGameCommand, ScoreHistoryCommand, ContentPage, OverviewPage, AppearingCommand, BindingContext (+1 more)

### Community 13 - "Global Styles"
Cohesion: 0.29
Nodes (9): CommonStates, Disabled, Normal, Off, On, PointerOver, ResourceDictionary, VisualState (+1 more)

### Community 14 - "End Game Dialog"
Cohesion: 0.22
Nodes (8): IsNotTopTen, IsTopTen, PlayAgainDialogCommand, PlayerName, QuitDialogCommand, ContentPage, GrandTotal.DisplayScore, GrandTotal.Name

### Community 15 - "Windows Host"
Cohesion: 0.29
Nodes (3): Yahtzee.WinUI, MauiWinUIApplication, App

### Community 16 - "App Styles"
Cohesion: 0.33
Nodes (6): CommonStates, Disabled, Normal, ResourceDictionary, VisualState, VisualStateGroup

### Community 17 - "Android Emulator Troubleshooting"
Cohesion: 0.50
Nodes (4): ADB server / bridge, ARM system image cannot boot on x86_64 host, Emulator 'waiting to be ready' hang (no ADB server), VirtualizationFirmwareEnabled=False red herring under Hyper-V

### Community 18 - "Yahtzee Logo Art"
Cohesion: 0.50
Nodes (4): Embedded Base64 PNG Raster (1536x1024), Four White Pip Dice Motif, Yahtzee Logo (red/gold banner with dice), Yahtzee Wordmark with Gold Swoosh

### Community 19 - "Raw Assets"
Cohesion: 0.67
Nodes (3): AboutAssets.txt (raw assets readme), MauiAsset build action, FileSystem.OpenAppPackageFileAsync

## Knowledge Gaps
- **148 isolated node(s):** `net10.0`, `coverlet.collector (6.0.4)`, `Microsoft.NET.Test.Sdk (17.14.1)`, `xunit (2.9.3)`, `xunit.runner.visualstudio (3.1.4)` (+143 more)
  These have ≤1 connection - possible missing edges or undocumented components. (Counts symbols only; 220 node(s) total have ≤1 connection when file, concept and rationale nodes are included.)
- **6 thin communities (<3 nodes) omitted from report** — run `graphify query` to explore isolated nodes.

## Suggested Questions
_Questions this graph is uniquely positioned to answer:_

- **Why does `GamePageModel` connect `Game Page Model Logic` to `Namespaces and Usings`, `Scoring Rules and Tests`, `Project Rules and Lessons`, `Persistence and Repositories`, `Scorecard Row Model`, `Conventions and Error Handling`?**
  _High betweenness centrality (0.249) - this node is a cross-community bridge._
- **What connects `net10.0`, `coverlet.collector (6.0.4)`, `Microsoft.NET.Test.Sdk (17.14.1)` to the rest of the system?**
  _148 weakly-connected nodes found - possible documentation gaps or missing edges._
- **Should `Namespaces and Usings` be split into smaller, more focused modules?**
  _Cohesion score 0.059506531204644414 - nodes in this community are weakly interconnected._
- **Why does `GamePage` connect `Game Page Bindings` to `Namespaces and Usings`?**
  _High betweenness centrality (0.121) - this node is a cross-community bridge._
- **Should `Scoring Rules and Tests` be split into smaller, more focused modules?**
  _Cohesion score 0.09183673469387756 - nodes in this community are weakly interconnected._
- **Should `Project Rules and Lessons` be split into smaller, more focused modules?**
  _Cohesion score 0.05708245243128964 - nodes in this community are weakly interconnected._
- **Should `App Bootstrap and Platforms` be split into smaller, more focused modules?**
  _Cohesion score 0.05813953488372093 - nodes in this community are weakly interconnected._