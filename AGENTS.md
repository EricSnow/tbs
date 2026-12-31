# AGENTS.md

Guidance for AI agents (Claude and others) and people working on **TBS**, a turn-based strategy game. "The requester" is whoever started the session. `INSTALL.md` covers building and testing; the [wiki](https://github.com/EricSnow/tbs/wiki) (published from `wiki/`) has an update note for every moderate or major change.

## Project at a glance

- **Stack:** C# on .NET 11 (`net11.0-windows`), MonoGame 3.8.6.1, DirectX 12 (`WindowsDX12`). Windows only.
- **Projects** (all in `TBS.sln`):
  - `Core/` → **`TBS.Core`**: the game rules (class library).
  - `UI/` → **`TBS.UI`**: the game executable: start-up, screens, drawing, input, MonoGame content.
  - `AI/` → **`TBS.AI`**: AI decision rules (plain .NET, no MonoGame).
  - `Tests/` → **`TBS.Tests`**: MSTest + FakeItEasy tests for all three, in `Tests/Core`, `Tests/UI`, `Tests/AI`.
- **Namespaces follow folders**, rooted at the project name (`Core/Maps/MapStore.cs` is `TBS.Core.Maps.MapStore`); the build fails otherwise (IDE0130).
- **Where code goes:**
  - **Game rules** (`TBS.Core`), by folder: `Units/`, `Maps/`, `Players/` (including the AI's turn), `Session/` (`GameSession`; one `IUnitAction` per unit menu action in `Session/Actions/`), `Saves/`, `Editor/`, `Pathfinding/`, `IO/`, `Settings/`, `Localization/`. Must be testable without a window.
  - **AI decisions** (`TBS.AI`): an `IDecision<TRequest, TResponse>` turns a plain-data request into a response; `DecisionFactory` creates them by name; a `DecisionHandler<TResponse>` (template method) carries the response out in the game (for example `AIPurchasing` / `PurchaseHandler`). No game types in `TBS.AI`.
  - **UI logic** (`TBS.UI`, unit-tested): `Layout/` (positions and sizes), `Rendering/` (sprites, animations, art loading, skins), `Input/`, and small helpers in the root (for example `BoardInteraction`, what clicks on the battle map do, `BoardMarkers`, what it shows on each tile, `ListChoice`, the lists of maps and saved games the menus browse, and `EditorItems` and `EditorSaving`, what the map editor's palette offers and whether a map may be saved). Only code touching the GPU or content pipeline is excluded from coverage.
  - **Drawing and input wiring only:** `UI/Screens/` and `UI/ScreenManagement/`. No rules here; move logic out so it can be tested.
- **Game rules never use graphics, content, raw input or the UI:** no `Microsoft.Xna.Framework.Graphics`, `.Content` or `.Input` types and nothing from `TBS.UI` in `TBS.Core`. MonoGame maths types (`Point`, `Rectangle`) are fine; tile positions are `Point`, never `Vector2`. `ArchitectureTests` enforces this (so a terrain's sprite lives in `TerrainSprites`, not on `Terrain`).
- **Outside world:** only through interfaces that tests fake: `TBS.Core.IO.IFileSystem` (files), `TBS.UI.Input.IInputDevices` and `IGameActivity` (input), `SettingsManager` (settings, in `%LOCALAPPDATA%\TBS\settings.xml`).
- **Data files** (keep their docs in step when you change them):
  - `UI/Content/Units.json` (unit stats), `UI/Content/DamageChart.json` (damage per attacker) and `UI/Content/Ranks.json` (veteran units' bonuses): format in each file's header comment.
  - `UI/Content/AI/*.json`: AI settings, documented in `AI_SETTINGS.md`.
  - `UI/Content/Maps/*.txt`: bundled maps, never written; the editor saves to `%LOCALAPPDATA%\TBS\Maps` (`MapStore`).
  - Saved games in `%LOCALAPPDATA%\TBS\Saves`: documented in `SAVE_FORMAT.md`; raise `SavedGame.CurrentVersion` when the format changes.
  - Pictures: the PNG and JPEG files in `UI/Content`, listed with their sheet layouts in `UI/Content/art.json` (a test checks it), loaded by `ArtLibrary`. Players replace them with skins in `%LOCALAPPDATA%\TBS\Skins`, documented in `SKINS.md` (update it when art, its sizes or the checks change).
  - Only the fonts go through MGCB (`UI/Content/Content.mgcb`).

## Build and test

```powershell
dotnet tool restore                                  # MGCB tools
dotnet build TBS.sln --configuration Release
dotnet test --project Tests/TBS.Tests.csproj         # INSTALL.md "Code coverage" shows the coverage options
dotnet run --project UI/TBS.UI.csproj
```

- **CI** (`.github/workflows/ci.yml`, check **Build and test**) builds, tests, and fails when *game logic* line coverage drops below **95%**. Game logic is all of `TBS.Core`, `TBS.UI` and `TBS.AI` except `TBS.UI.Screens.*` and `TBS.UI.ScreenManagement.*`. `master` requires this check.
- **Warnings are errors** in every build, on CI and locally (`Directory.Build.props`), except package advisories (NU1901–NU1904).
- **VS Code:** `.vscode/` makes <kbd>F5</kbd> build and run the game, and suggests the C# Dev Kit; `VSCODE_SETUP.md` is a guide for beginners. The path in `launch.json` contains the target framework: change it when `TargetFramework` changes.
- **No SDK** (for example in a cloud session)? Push to the PR and read the check run's annotations. Rendering and screens can't be tested automatically, so list what needs a manual run in the PR.

## Code conventions

- **Formatting:** `.editorconfig` holds the rules. `.cs` files use tabs, CRLF and a UTF-8 BOM (a few older files have no BOM; keep whichever the file has). `using` directives go `System` first, no blank lines between groups. Keep diffs minimal; don't reformat untouched code.
- **One type per file**, named after the type (classes, records, interfaces, enums, delegates). Truly private helpers may stay nested, like `UnitAnimations`' `Slide`.
- **Names are in English. No global state:** pass dependencies in (for example `TbsGame` initialises `MouseTracker`/`KeyboardTracker`; screens get the game from `ScreenManager.Game`).
- **Visibility:** keep each project's public surface to what other projects use.
  - `TBS.Core` and `TBS.AI`: `public` only when another project uses it (or a public signature exposes it); otherwise `internal`. Tests see internals through `InternalsVisibleTo`, so test-only seams (like constructors taking `IFileSystem`) stay `internal`.
  - `TBS.UI` (the executable): all types `internal`.
  - `private protected` for members only same-project subclasses (or tests) need; plain `protected` only for a subclass in another project, like `PurchaseHandler` deriving from `TBS.AI`'s `DecisionHandler`.
  - Write the access modifier on every top-level type.
  - Public types and members in `TBS.Core` and `TBS.AI` need XML doc comments (the build fails without them, CS1591); use `<inheritdoc/>` on overrides and interface implementations.
- **Shared build settings** (product, neutral language, `InternalsVisibleTo`) live in `Directory.Build.props`; project files keep only what is specific to them.
- **Packages** come only from nuget.org (`nuget.config`, package source mapping), and each project commits its `packages.lock.json`. A package change must include the updated lock files: CI restores in locked mode and fails with NU1004 otherwise (`INSTALL.md`, "Where packages come from").
- **User-facing text** goes in `Core/Localization/Strings.resx` **and** every translation (`Strings.fr.resx`, `Strings.es.resx`), with the same keys and placeholders (a test checks this), and a `<comment>` explaining any placeholders. The money symbol is the only exception.
- **Settings format:** when it changes, raise `GeneralSettings.CurrentVersion` and convert older files in `UpgradeFrom`.
- **Tests:** every game-logic change comes with tests (test-first encouraged; same PR is fine). Fake external dependencies with FakeItEasy, refactoring behind an interface if needed. `[ExcludeFromCodeCoverage(Justification = "...")]` only for thin wrappers around the OS or graphics.
- **Design:** SOLID, DRY, KISS, YAGNI. Small, readable classes over clever code. No features, options or abstractions nobody asked for.
- **Comments** explain *why*, not what. Internal members get XML doc comments when their purpose isn't obvious; public ones always (see Visibility).

## Working on an issue

1. **Plan on the issue first:** small, ordered steps of about 30 minutes, each with a done-check, posted as one task list (`- [ ]`) and ticked off as they land, so anyone can see where things stand and resume.
2. **Open a draft PR early** linking the issue (`Fixes #N`, or `Part of #N` when the issue stays open). One issue per PR.
3. **Commit and push early and often,** so work survives a session ending. At the end of a session, comment on the issue: done, next, open questions.
4. **Write an update note** for moderate or major changes: what changed for players and in code, as one page, `wiki/Update-YYYY‐MM‐DD-<Topic-with-hyphens>.md`, whose first line is `_Update YYYY-MM-DD: <Title>_`. CI's **Check update notes** step checks both:
   - **The name:** the date uses `‐` (U+2010), not `-`, which the wiki turns into spaces in titles. No colons (Windows file names).
   - **The first line:** the same date, with `-`, and the title the wiki's list shows.

   Don't edit the list in `wiki/Home.md` or the README: the **Wiki** workflow builds the list from the pages when it publishes `wiki/` on `master` (pull requests show it in that workflow's log). Edits on the wiki website are overwritten.

## Unattended runs

Three scheduled tasks run in the background. They follow everything above, plus the rules below. All of them post their status on [#67 Agent status](https://github.com/EricSnow/tbs/issues/67), never merge, and never change labels on issues without an `agent-*` label.

### Issue worker (every 4 hours)

- **One `agent-*` label per issue;** when an issue gets a new one, remove the others:
  - `agent-ready`: queued by the requester;
  - `agent-work-in-progress`: claimed by a run;
  - `agent-needs-input`: waiting for the requester;
  - `agent-work-done`: the PR is green and ready for review.
- **Picking (one issue per run):**
  - Skip issues blocked by an open issue (GitHub "blocked by"), and parents with open sub-issues (work the sub-issues instead).
  - Then pick, in order: an `agent-needs-input` issue the requester has answered since the question; else an `agent-work-in-progress` issue; else the oldest `agent-ready` issue.
- **Taking up an issue:** read it, its comments and the code it touches (it may be partly done or out of date), then post a plan or adjust the existing one, saying why.
- **Steps:** push and tick after each one; stop when the issue is done or after about four steps.
- **No one to ask:** post the requester's decisions as questions on the issue, each with a recommended option, and label it `agent-needs-input`. Don't guess.
- **Status:** a comment on #67 (picked, finished, needs the requester) and a session note on the issue.

### Daily audit (about 1:40am Pacific)

Works no issues and opens no PRs, except to fix a red master.

1. **Master build:** if master's **Build and test** is red, it fixes it on an `audit/fix-build-YYYY-MM-DD` PR, following the PR rules below.
2. **Audit:** it files up to 3 new issues (problem, design, plan, open questions, size), with the `audit` label and a type (Bug or Feature) but no `agent-*` label: the requester decides what to queue.
   - **Daily focus:** Mon security and upgrades, Tue bugs, Wed tests, Thu refactoring, Fri performance, Sat features (ideas from similar games and projects, respecting their licences, never copying their code), Sun CI and docs.
   - **No repeats:** it checks open and closed issues first, so it files no duplicates and doesn't reopen rejected ideas.
3. **Status:** a "Daily audit" comment on #67.

### Daily issue refinement (about 5:10am Pacific)

Keeps the open issues tidy. It writes no PR code and opens no branches; it may put sample code in issues.

1. **Duplicates:** it keeps one issue: the one with a PR, a plan or work done, otherwise the oldest or most detailed.
   - **Whole duplicates:** it moves anything missing into the kept issue, then labels the other `duplicate`, links it and closes it as a duplicate.
   - **Partial duplicates:** it moves the overlap into the kept issue and edits it out of the other.
   - **Comments:** every edit or closure gets one saying what moved where (GitHub keeps the edit history).
2. **Decomposition:** an issue too big for one PR becomes a tracking parent.
   - **Sub-issues:** GitHub sub-issues, each with its own plan, ordered by "blocked by" dependencies. They copy the parent's type and labels, `agent-ready` included.
   - **The parent** loses its `agent-*` label.
   - **Related issues** get "Related: #N" comments.
3. **Hands off:** it leaves issues alone while they're worked on (`agent-work-in-progress`, `agent-needs-input`, or an open PR) and never touches PRs. It never invents requirements: when unsure, it comments "possible overlap with #N".
4. **Status:** an "Issue refinement" comment on #67.

## Pull requests and CI

- **Drafts may be red** (build, coverage gate or tests) while the issue is in progress; keep them as close to green as possible.
- **Before "Ready for review",** CI must be green.
- **Never get to green by cheating:** don't lower the coverage threshold, skip or delete tests, or exclude code from coverage. If a gate seems wrong, raise it with the requester.
- **PR descriptions** say what changed for the player, what changed in code, and what still needs a manual check in the game.
- **Dependabot** opens update PRs weekly (`.github/dependabot.yml`), with the MonoGame packages and tools in one PR and the Serilog and `Microsoft.Extensions` packages in another. It reads the projects with the SDK that `global.json` names, so raise that together with `TargetFramework`: with an older one it skips their packages without an error. The requester reviews and merges the PRs; agents don't. A MonoGame update needs a run in the game before merging, because CI can't see the screen.

## How to work with the requester

- **Be thorough.** Think through trade-offs and edge cases before changing code. Never trade correctness or readability for a shorter answer. Keep explanations clear and to the point.
- **Ask when it matters.** Before work that is ambiguous, conflicts with existing code or would be expensive to redo, ask, offering a recommended option. For small, clear tasks, proceed and state your assumptions. Never invent requirements, data or results.
- **Report honestly:** what was verified (CI, tests) and what wasn't (for example, "not run in-game").
