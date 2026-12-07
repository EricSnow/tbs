# CLAUDE.md

Guidance for Claude sessions working on **TBS**, a turn-based strategy game. Shared by everyone on the project: "the requester" is whoever started the session. `README.md` has the full history and details.

## Project at a glance

- **Stack:** C# on .NET 11 (`net11.0-windows`), MonoGame 3.8.6.1, DirectX 12 (`WindowsDX12`). Windows only.
- **Layout:**
  - `Windows/` is the game (assembly `TBS`). `AI/` holds the AI decision rules (`TBS.AI`, plain .NET with no MonoGame). `Tests/` holds MSTest + FakeItEasy unit tests (`TBS.Tests`) for both. `TBS.sln` contains all three.
- **Where code goes:**
  - **Game rules:** `GameSession`, `Unit`, `Player`, `PlayerAI`, `Map`, `AStar` and similar. Must be testable without a window.
  - **AI decisions:** `TBS.AI`. Each `IDecision<TRequest, TResponse>` turns a plain-data request into a response; `DecisionFactory` creates them by name; a `DecisionHandler<TResponse>` (template method) carries responses out in the game (for example `AIPurchasing` / `PurchaseHandler`). Keep game types out of `TBS.AI`.
  - **Layout and maths:** `BoardView`, `HudLayout`. Kept free of graphics so they can be tested.
  - **Drawing helpers:** `Rendering/` (`TBS.Rendering`): `Sprite`, `TerrainSprites`, `UnitAnimations`, `UnitColours`, `UnitSheets`, `UnitSpriteFiles`. Logic here is unit-tested; only code that touches the GPU or content pipeline is excluded from coverage.
  - **Drawing and input wiring only:** `Screens/` and `ScreenManager/`. No rules here; move logic out so it can be tested.
- **Game rules never use graphics, content or raw input:** no `Microsoft.Xna.Framework.Graphics`, `.Content` or `.Input` types, and no types from `Screens`, `ScreenManager`, `Rendering` or `Input`. MonoGame's maths types (`Vector2`, `Point`, `Rectangle`) are fine. `ArchitectureTests` enforces this; for example, a terrain's sprite lives in `TerrainSprites`, not on `Terrain`.
- **Outside world:** reach it only through interfaces that tests fake:
  - `IO/IFileSystem` for files.
  - `Input/IInputDevices` and `IGameActivity` for input.
  - `SettingsManager` for settings, which live in `%LOCALAPPDATA%\TBS\settings.xml`.
- **Data files:** `Content/Units.xml`, `Content/Maps/*.txt`; art via MGCB (`Content/Content.mgcb`).

## Build and test

```powershell
dotnet tool restore                                  # MGCB tools
dotnet build TBS.sln --configuration Release
dotnet test --project Tests/TBS.Tests.csproj         # README.md "Code coverage" shows the coverage options
dotnet run --project Windows/Windows.csproj
```

- **CI** (`.github/workflows/ci.yml`, check name **Build and test**) builds, runs the tests and fails when *game logic* line coverage drops below **95%**. Game logic is everything in `TBS` and `TBS.AI` except `TBS.Screens.*` and `TBS.ScreenManager.*`. `master` requires this check to pass.
- **No SDK?** Without a local SDK (for example in a cloud session), push to the PR and read the results from the check run's annotations. Rendering and the screens can't be tested automatically, so list anything that needs a manual run in the PR.

## Code conventions

- **Formatting:** `.editorconfig` holds the rules; editors apply them automatically.
  - `.cs` files use tabs, CRLF line endings and a UTF-8 BOM. A few older files have no BOM; keep whichever the file has.
  - `using` directives go `System` first, with no blank lines between groups.
  - Keep diffs minimal; don't reformat untouched code.
- **One type per file**, named after the type: classes, records, interfaces, enums and delegates. Truly private helper classes may stay nested, like `AStar`'s `Node`.
- **Names are in English.** No global state: pass dependencies in (for example `TbsGame` initialises `MouseTracker`/`KeyboardTracker`; screens get the game from `ScreenManager.Game`).
- **Shared build settings** (product, neutral language, `InternalsVisibleTo` for the tests) live in `Directory.Build.props`. Project files keep only what is specific to them.
- **User-facing text** goes in `Windows/Localization/Strings.resx` **and** `Strings.fr.resx`, with the same keys and placeholders (a test checks this). Add a `<comment>` explaining any placeholders. The money symbol is the only exception.
- **Settings format:** when you change it, raise `GeneralSettings.CurrentVersion` and convert older files in `UpgradeFrom`.
- **Tests:** every change to game logic comes with tests.
  - Writing the test first is encouraged, but tests in the same PR are fine.
  - Fake external dependencies with FakeItEasy; refactor behind an interface if needed.
  - Use `[ExcludeFromCodeCoverage(Justification = "...")]` only for thin wrappers around the OS or graphics.
- **Design:** favour SOLID, DRY, KISS and YAGNI.
  - Prefer small, readable classes over clever code.
  - Don't add features, options or abstractions nobody asked for.
- **Comments:** explain *why*, not what. Public and internal members get XML doc comments when their purpose isn't obvious.

## Working on an issue

1. **Plan on the issue first.** Break the feature, bug or task into small, ordered steps (about 30 minutes each), each with a clear done-check. Post them as one task list (`- [ ]`) on the issue, and tick steps off as they land, so anyone can see where things stand and resume.
2. **Open a draft PR early** that links the issue (`Fixes #N`, or `Part of #N` when the issue stays open). One issue per PR.
3. **Commit and push early and often,** so work survives a session ending (for example, running out of tokens). At the end of a session, leave a short comment on the issue: done, next, open questions.
4. **Keep the README current:** add a dated `## Update YYYY-MM-DD: <topic>` section to `README.md` describing user-visible changes.

## Pull requests and CI

- **Drafts may be red.** A *draft* PR may fail to build, miss the coverage gate or have failing tests while its issue is in progress. Keep it as close to green as possible.
- **Before "Ready for review",** CI must be green.
- **Never get to green by cheating:** don't lower the coverage threshold, skip or delete tests, or exclude code from coverage. If the gate itself seems wrong, raise it with the requester.
- **PR descriptions** say what changed for the player, what changed in code, and what still needs a manual check in the game.

## How to work with the requester

- **Be thorough.** Think through trade-offs and edge cases before changing code. Never trade correctness or readability for a shorter answer. Keep explanations clear and to the point.
- **Ask when it matters.** Before work that is ambiguous, conflicts with existing code, or would be expensive to redo, ask clarifying questions and offer a recommended option. For small, clear tasks, proceed and state any assumptions. Never invent requirements, data or results.
- **Report honestly.** Say what was verified (CI, tests) and what wasn't (for example, "not run in-game").
