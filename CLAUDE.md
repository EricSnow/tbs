# CLAUDE.md

Guidance for Claude sessions working on **TBS**, a turn-based strategy game. Shared by everyone on the project: "the requester" is whoever started the session. `INSTALL.md` covers building and testing; the [wiki](https://github.com/EricSnow/tbs/wiki) (published from `wiki/`) has an update note for every moderate or major change.

## Project at a glance

- **Stack:** C# on .NET 11 (`net11.0-windows`), MonoGame 3.8.6.1, DirectX 12 (`WindowsDX12`). Windows only.
- **Projects** (all in `TBS.sln`):
  - `Core/` → **`TBS.Core`**: the game rules (a class library).
  - `UI/` → **`TBS.UI`**: the game itself (the executable, `TBS.UI.exe`): start-up, screens, drawing, input and the MonoGame content.
  - `AI/` → **`TBS.AI`**: AI decision rules (plain .NET, no MonoGame).
  - `Tests/` → **`TBS.Tests`**: MSTest + FakeItEasy unit tests for all three, in `Tests/Core`, `Tests/UI` and `Tests/AI`.
- **Namespaces follow folders**, rooted at the project name (for example `Core/Maps/MapStore.cs` is `TBS.Core.Maps.MapStore`). The build warns otherwise (IDE0130).
- **Where code goes:**
  - **Game rules** (`TBS.Core`): `Units/` (`Unit`, `UnitDefinition`, `UnitCatalog`), `Maps/` (`Map`, `MapStore`, `MapDocument`, `MapChecks`, `Battlefield`, `TileDistance`, `Terrain`, `Building`, `GameData`), `Players/` (`Player`, `PlayerAI`, `AIUnitTurn`, `AIPurchasing`, `AITransport`), `Session/` (`GameSession`, and one `IUnitAction` class per unit menu action in `Session/Actions/`), `Saves/` (`SaveStore`, `SavedGame`), `Editor/` (`EditorTools`), `Pathfinding/` (`AStar`, `MoveRoute`), plus `IO/`, `Settings/` and `Localization/`. Must be testable without a window.
  - **AI decisions** (`TBS.AI`): each `IDecision<TRequest, TResponse>` turns a plain-data request into a response; `DecisionFactory` creates them by name; a `DecisionHandler<TResponse>` (template method) carries responses out in the game (for example `AIPurchasing` / `PurchaseHandler`). Keep game types out of `TBS.AI`.
  - **UI logic** (`TBS.UI`, unit-tested):
    - `Layout/`: `BoardView`, `HudLayout`, `EditorPalette`, `ContextMenuLayout`, `MenuPointer`, `MessageBoxLayout`, `ChecklistLayout`, `MenuFit`.
    - `Rendering/`: `Sprite`, `TerrainSprites`, `UnitAnimations`, `UnitColours`, `UnitSheets`, `UnitSpriteFiles`, `ArtManifest`, `ArtLibrary`, `ImageHeader`, and the skins (`SkinStore`, `SkinResolver`, `ActiveSkin`).
    - `Input/`: `MouseTracker`, `KeyboardTracker`, `IInputDevices`, `IGameActivity`.
    - In the root: `BoardInteraction` (what clicks on the battle map do), `ContextMenuLabels`, `DebugOverlay`, `DisplayResolutions`, `DisplayChoice`, `DisplayChangeCountdown`, `TeamChoices`, `MoneyLabel`, `Cycle`.
    - Only code that touches the GPU or content pipeline is excluded from coverage.
  - **Drawing and input wiring only:** `UI/Screens/` and `UI/ScreenManagement/`. No rules here; move logic out so it can be tested.
- **Game rules never use graphics, content, raw input or the UI:** `TBS.Core` has no `Microsoft.Xna.Framework.Graphics`, `.Content` or `.Input` types and nothing from `TBS.UI`. MonoGame's maths types (`Point`, `Rectangle`) are fine, and tile positions are `Point`, never `Vector2`: the screens convert them to draw. `ArchitectureTests` enforces this; for example, a terrain's sprite lives in `TerrainSprites`, not on `Terrain`.
- **Outside world:** reach it only through interfaces that tests fake:
  - `TBS.Core.IO.IFileSystem` for files.
  - `TBS.UI.Input.IInputDevices` and `IGameActivity` for input.
  - `SettingsManager` for settings, which live in `%LOCALAPPDATA%\TBS\settings.xml`.
- **Data files:** `UI/Content/Units.json` (price, movement, weapons and so on of each unit) and `UI/Content/DamageChart.json` (damage per attacker: defaults per grouping plus exceptions), each with its format in its header comment, `UI/Content/AI/*.json` (AI settings, documented in `AI_SETTINGS.md`: update it when a setting changes), `UI/Content/Maps/*.txt` (bundled maps, never written; the editor saves to `%LOCALAPPDATA%\TBS\Maps`, see `MapStore`), saved games in `%LOCALAPPDATA%\TBS\Saves` (documented in `SAVE_FORMAT.md`: update it and raise `SavedGame.CurrentVersion` when the format changes); pictures are the PNG and JPEG files in `UI/Content`, listed with their sheet layouts in `UI/Content/art.json` (update it when you add or change one; a test checks it) and loaded by `ArtLibrary`; players replace them with skins in `%LOCALAPPDATA%\TBS\Skins` (documented in `SKINS.md`: update it when art, its sizes or the checks change); only the fonts go through MGCB (`UI/Content/Content.mgcb`).

## Build and test

```powershell
dotnet tool restore                                  # MGCB tools
dotnet build TBS.sln --configuration Release
dotnet test --project Tests/TBS.Tests.csproj         # INSTALL.md "Code coverage" shows the coverage options
dotnet run --project UI/TBS.UI.csproj
```

- **CI** (`.github/workflows/ci.yml`, check name **Build and test**) builds, runs the tests and fails when *game logic* line coverage drops below **95%**. Game logic is everything in `TBS.Core`, `TBS.UI` and `TBS.AI` except `TBS.UI.Screens.*` and `TBS.UI.ScreenManagement.*`. `master` requires this check to pass.
- **No SDK?** Without a local SDK (for example in a cloud session), push to the PR and read the results from the check run's annotations. Rendering and the screens can't be tested automatically, so list anything that needs a manual run in the PR.

## Code conventions

- **Formatting:** `.editorconfig` holds the rules; editors apply them automatically.
  - `.cs` files use tabs, CRLF line endings and a UTF-8 BOM. A few older files have no BOM; keep whichever the file has.
  - `using` directives go `System` first, with no blank lines between groups.
  - Keep diffs minimal; don't reformat untouched code.
- **One type per file**, named after the type: classes, records, interfaces, enums and delegates. Truly private helper classes may stay nested, like `UnitAnimations`' `Slide`.
- **Names are in English.** No global state: pass dependencies in (for example `TbsGame` initialises `MouseTracker`/`KeyboardTracker`; screens get the game from `ScreenManager.Game`).
- **Visibility:** keep each project's public surface to what other projects use.
  - `TBS.Core` and `TBS.AI` are libraries: a type or member is `public` only when another project uses it (or a public signature exposes it); everything else is `internal`. Tests see internals through `InternalsVisibleTo`, so test-only seams (for example the constructors taking `IFileSystem`) stay `internal`.
  - `TBS.UI` is the executable: all its types are `internal`.
  - Use `private protected` for members only subclasses in the same project (or the tests) need; plain `protected` only when a subclass lives in another project, like `PurchaseHandler` deriving from `TBS.AI`'s `DecisionHandler`.
  - Write the access modifier on every top-level type.
  - Public types and members in `TBS.Core` and `TBS.AI` need XML doc comments: those projects generate a documentation file, so the build warns (CS1591) otherwise. Use `<inheritdoc/>` on overrides and interface implementations.
- **Shared build settings** (product, neutral language, `InternalsVisibleTo` for the tests) live in `Directory.Build.props`. Project files keep only what is specific to them.
- **User-facing text** goes in `Core/Localization/Strings.resx` **and** every translation (`Strings.fr.resx`, `Strings.es.resx`), with the same keys and placeholders (a test checks this). Add a `<comment>` explaining any placeholders. The money symbol is the only exception.
- **Settings format:** when you change it, raise `GeneralSettings.CurrentVersion` and convert older files in `UpgradeFrom`.
- **Tests:** every change to game logic comes with tests.
  - Writing the test first is encouraged, but tests in the same PR are fine.
  - Fake external dependencies with FakeItEasy; refactor behind an interface if needed.
  - Use `[ExcludeFromCodeCoverage(Justification = "...")]` only for thin wrappers around the OS or graphics.
- **Design:** favour SOLID, DRY, KISS and YAGNI.
  - Prefer small, readable classes over clever code.
  - Don't add features, options or abstractions nobody asked for.
- **Comments:** explain *why*, not what. Internal members get XML doc comments when their purpose isn't obvious; public ones always do (see Visibility).

## Working on an issue

1. **Plan on the issue first.** Break the feature, bug or task into small, ordered steps (about 30 minutes each), each with a clear done-check. Post them as one task list (`- [ ]`) on the issue, and tick steps off as they land, so anyone can see where things stand and resume.
2. **Open a draft PR early** that links the issue (`Fixes #N`, or `Part of #N` when the issue stays open). One issue per PR.
3. **Commit and push early and often,** so work survives a session ending (for example, running out of tokens). At the end of a session, leave a short comment on the issue: done, next, open questions.
4. **Write an update note** for moderate or major changes, describing what changed for players and in code. CI's **Check update notes** step checks that these three parts agree:
   - **The page:** add `wiki/Update-YYYY‐MM‐DD-<Topic-with-hyphens>.md`. Write the date with `‐` (U+2010), not `-`, because the wiki turns `-` into spaces in page titles. Leave colons out, because Windows can't have them in file names.
   - **The list:** add the page at the top of the update notes in `wiki/Home.md`.
   - **The README:** point its `Last update:` line at the page.
   
   A workflow publishes `wiki/` to the wiki when it reaches `master`; edits made on the wiki website are overwritten.

## Unattended runs

A scheduled task works issues labelled `agent-ready` in the background, every 4 hours. Its runs follow everything above, plus the rules below.

- **One `agent-*` label per issue.** Whenever an issue gets a new one, remove the others.
  - `agent-ready`: queued by the requester.
  - `agent-work-in-progress`: claimed by a run.
  - `agent-needs-input`: waiting for the requester.
  - `agent-work-done`: the PR is green and ready for review.
- **Picking an issue:**
  - Skip issues that are blocked by an open issue (GitHub's "blocked by" dependencies) and parents with open sub-issues: work the sub-issues instead.
  - First, an `agent-needs-input` issue that the requester has answered since the question was asked.
  - Then, an `agent-work-in-progress` issue.
  - Then, the oldest open `agent-ready` issue.
  - One issue per run.
- **Taking up an issue:** read it, its comments and the code it touches; it may be partly done or out of date. Then post a plan, or adjust the existing one as needed (say why in a comment).
- **Steps:** plan in steps of about 30 minutes. Push and tick the step after each one. Stop after the issue is done, or after about four steps.
- **No one to ask:** when a decision is the requester's, post the questions on the issue, each with a recommended option, and label it `agent-needs-input`. Don't guess.
- **Status:** end every run with a comment on [#67 Agent status](https://github.com/EricSnow/tbs/issues/67) (what was picked, what was finished, what needs the requester), and a session note on the issue.
- **Never merge,** and never change labels on issues that aren't marked `agent-*`.

### Daily audit

A second scheduled task runs every night at about 2am Pacific. It works no issues and opens no PRs, with one exception:

1. **Master build:** if master's **Build and test** is red, it fixes it on an `audit/fix-build-YYYY-MM-DD` PR, following the PR rules below. It never merges.
2. **Audit:** it files up to 3 new issues, each with a problem, design, plan, open questions and size. Each day has a focus: Mon security and upgrades, Tue bugs, Wed tests, Thu refactoring, Fri performance, Sat features (ideas from similar games and projects, respecting their licences and never copying their code), Sun CI and docs.
   - Issues get the `audit` label and a type (Bug or Feature), but no `agent-*` label: the requester decides what to queue.
   - It checks open and closed issues first, so it doesn't file duplicates or reopen rejected ideas.
3. **Status:** it posts a "Daily audit" comment on #67.

### Daily issue refinement

A third scheduled task runs every morning at about 5:30am Pacific and keeps the open issues tidy. It writes no code for PRs and opens no branches; it may put sample code in issues.

1. **Duplicates:** when open issues overlap, it keeps one (the one with a PR, a plan or work done, otherwise the oldest or most detailed).
   - **Whole duplicates:** it moves anything missing into the kept issue, labels the duplicate `duplicate`, comments with the link and closes it as a duplicate.
   - **Partial duplicates:** it moves the overlapping part into the kept issue and edits it out of the other.
   - **Edits are explained:** every edit or closure gets a comment saying what moved where. GitHub keeps the edit history.
2. **Decomposition:** an issue too big for one PR becomes a parent with GitHub sub-issues, each with its own plan, and "blocked by" dependencies for their order.
   - **Labels:** sub-issues copy the parent's type and labels, `agent-ready` included.
   - **The parent** loses its `agent-*` label and becomes a tracking issue.
   - **Related issues** get "Related: #N" comments.
3. **Hands off:** it leaves issues alone while they're being worked on: `agent-work-in-progress`, `agent-needs-input`, or with an open PR. It never touches PRs, and never invents requirements: when unsure, it comments "possible overlap with #N" instead of acting.
4. **Status:** it posts an "Issue refinement" comment on #67.

## Pull requests and CI

- **Drafts may be red.** A *draft* PR may fail to build, miss the coverage gate or have failing tests while its issue is in progress. Keep it as close to green as possible.
- **Before "Ready for review",** CI must be green.
- **Never get to green by cheating:** don't lower the coverage threshold, skip or delete tests, or exclude code from coverage. If the gate itself seems wrong, raise it with the requester.
- **PR descriptions** say what changed for the player, what changed in code, and what still needs a manual check in the game.

## How to work with the requester

- **Be thorough.** Think through trade-offs and edge cases before changing code. Never trade correctness or readability for a shorter answer. Keep explanations clear and to the point.
- **Ask when it matters.** Before work that is ambiguous, conflicts with existing code, or would be expensive to redo, ask clarifying questions and offer a recommended option. For small, clear tasks, proceed and state any assumptions. Never invent requirements, data or results.
- **Report honestly.** Say what was verified (CI, tests) and what wasn't (for example, "not run in-game").
