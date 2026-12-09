_Update 2026-12-06: Separate projects for the rules and the game (refactor 3 of 4)_

Third part of the project reorganisation (#34, #37). Nothing changes for players; the game's executable is now `TBS.UI.exe`.
* **Three projects:**
  * **`TBS.Core`** (`Core/`): the game rules, as a class library. It only references MonoGame's framework, for its maths types.
  * **`TBS.UI`** (`UI/`): the game itself. Start-up, screens, drawing, input and the MonoGame content (`UI/Content`).
  * **`TBS.AI`** (`AI/`): unchanged.
  * Run the game with `dotnet run --project UI/TBS.UI.csproj`.
* **Folders group the code, and namespaces follow them**, rooted at the project name (for example `TBS.Core.Maps.MapStore`). The build warns when a namespace doesn't match its folder (IDE0130, enforced with `EnforceCodeStyleInBuild`).
  * Core: `Units/`, `Maps/`, `Players/`, `Session/`, `Editor/`, `Pathfinding/`, `IO/`, `Settings/`, `Localization/`.
  * UI: `Input/`, `Layout/`, `Rendering/`, `Screens/`, and `ScreenManagement/` (renamed from `ScreenManager/` so the namespace and the class don't share a name).
* **`MouseInput` / `KeyboardInput` are now `MouseTracker` / `KeyboardTracker`.** MonoGame has its own `KeyboardInput` class, which clashed once our input classes had their own namespace.
* **Tests mirror the projects:** `Tests/Core`, `Tests/UI`, `Tests/AI`.
  * `ArchitectureTests` checks that `TBS.Core` uses no graphics, content, input or `TBS.UI` types, and doesn't reference `TBS.UI`.
* **The CI coverage gate** measures `TBS.Core` + `TBS.UI` + `TBS.AI`, without `TBS.UI.Screens` and `TBS.UI.ScreenManagement`.
* **Temporary:** `TBS.Core` lets `TBS.UI` see its internal types (`InternalsVisibleTo`). Part 4 (#38) replaces this with a public API.

[Back to the update notes](Home#update-notes)
