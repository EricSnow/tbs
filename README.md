# TBS

## About
T.B.S. - Tiny Battle Simulacrum

A fan made Advance Wars style turn based strategy game using MonoGame and C#.

## Authors
* Nicolas Faure (original)
* Eric Snow (forked update)

## License
The game is licensed under the [Apache License 2.0](http://www.apache.org/licenses/LICENSE-2.0).

## Update 2017-10-26: Initial commits after original project fork
Wanting to learn more about MonoGame I pulled down TBS.  To start out I decided I would update the project to use the latest version of the framework.  All credit to Nicolas Faure for developing all of the TBS source code in the project this one was forked from.

* Updated to work with MonoGame 3.6 and Visual Studio 2017.  
* Moved content to use the MonoGame Pipeline Tool and the Content.mgcb file.
* Update Menu.spritefont to use Arial font rather than Segoe UI Mono which wasn't available on my system.

~~MonoGame 3.6 will need to be installed to get the MonoGame Pipeline Tool and to build this code:
http://www.monogame.net/2017/03/01/monogame-3-6/~~

## Update 2026-11-30: MonoGame 3.8.6.1
* Upgraded from MonoGame 3.6 to MonoGame 3.8.6.1 (`MonoGame.Framework.WindowsDX`).
* Converted the project to an SDK-style `.csproj` targeting .NET 9 (`net9.0-windows`); MonoGame is now pulled from NuGet instead of a machine-wide install.
* Content is built automatically by the `MonoGame.Content.Builder.Task` NuGet package. The MGCB Editor is a local .NET tool pinned in `.config/dotnet-tools.json`.
* Removed committed content-pipeline build output (`Content/bin`, `Content/obj`) and fixed `.gitignore` so it stays out.

### Building
~~Requirements: the [.NET 9 SDK](https://dotnet.microsoft.com/download) (or newer) on Windows, plus the [DirectX June 2010 runtime](https://www.microsoft.com/en-us/download/details.aspx?id=8109) for audio and gamepad support. No separate MonoGame installer is needed.~~ See the .NET 11 section below.

```
dotnet tool restore
dotnet run --project UI/TBS.UI.csproj
```

To edit content, run `dotnet mgcb-editor UI/Content/Content.mgcb`. Visual Studio 2022 or newer can also open `TBS.sln` directly.

## Update 2026-11-30: .NET 11 and DirectX 12
* Retargeted from .NET 9 (which reached end of support on 2026-11-10) to .NET 11 (`net11.0-windows`).
* Switched graphics from Direct3D 11 (`MonoGame.Framework.WindowsDX`) to Direct3D 12, using MonoGame's new native backend (`MonoGame.Framework.Native` + `MonoGame.Runtime.Windows.DX12`, platform `WindowsDX12`). Window and input now go through SDL2 and audio through XAudio2.
* Full screen is now MonoGame's borderless full screen at the desktop resolution, so the game no longer depends on Windows Forms.
* Code audit fixes, including a crash in the map editor on maps with ships, the "Attack" option being missed on wide maps, and the currency symbol, which was saved in a legacy encoding. See the pull request for the full list.

### Building
Requirements:
* Windows 10 or 11 with a Direct3D 12 GPU (feature level 11_0 or higher).
* The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Visual Studio 2026 or newer can open `TBS.sln` directly.

No MonoGame installer is needed, and the old DirectX June 2010 runtime is no longer required.

```
dotnet tool restore
dotnet run --project UI/TBS.UI.csproj
```

To edit content, run `dotnet mgcb-editor UI/Content/Content.mgcb`.

## Update 2026-11-30: Win condition
* A player loses immediately when their HQ is captured. A player with no units also loses if they own no building that can produce units (Factory, Port or Airport), or if they can't afford any unit those buildings offer and have no income to save up for one. When one player is left, an overlay announces the winner and the day, and Enter returns to the main menu.
* On maps with 3 or 4 players, a defeated player's units are removed, their buildings become neutral and their turns are skipped until one player remains. If the human player is knocked out first, the game ends with a defeat message.

## Update 2026-12-01: Localization
* All text shown to the player now comes from .NET resource files in `Windows/Localization`: menus, messages, the in-game HUD and context menu, game over messages, map loading errors, and the names of units, terrains and buildings. The currency symbol is still part of the code.
* English is the neutral language (`Strings.resx`). A French translation (`Strings.fr.resx`) is included; it was machine-assisted and should be reviewed by a native speaker.
* Options → Language switches between the Windows display language (the default), English and French. The choice is saved in the settings.

### Adding a language
1. Copy `Core/Localization/Strings.fr.resx` to `Strings.<culture>.resx` (for example `Strings.de.resx`) and translate the values. Keep `{0}`, `{1}` placeholders and `\n` line breaks. The comments in `Strings.resx` explain each placeholder.
2. Add the language to `Languages.Available` in `Core/Localization/Languages.cs`, with its name written in that language.
3. The fonts in `UI/Content/Fonts` contain Latin-1 characters (plus €, Œ/œ and typographic quotes). For other scripts, add the needed character ranges to the `.spritefont` files and make sure the font has those glyphs.

Unit, terrain and building names use the keys `Unit_`, `Terrain_` and `Building_` followed by the ID from `Units.xml` or the map files, with spaces and hyphens removed (for example `Unit_BattleCopter`). The build generates the `TBS.Localization.Strings` class from `Strings.resx`; there is no designer file to update.

## Update 2026-12-01: Unit tests
* Unit tests live in their own project, `Tests/TBS.Tests.csproj` (in `TBS.sln`). They use [MSTest](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-intro) (through `MSTest.Sdk`, pinned in `global.json`) and [FakeItEasy](https://fakeiteasy.github.io/) for fakes.
* The game rules moved out of the gameplay screen into `GameSession`, so they can be tested without a window. Code that touches the outside world goes through small interfaces that tests replace with fakes: `IFileSystem` (map files, settings, `Units.xml`), `IInputDevices` (keyboard, mouse, gamepad, touch) and `IGameActivity` (whether the window has focus).
* GitHub Actions builds the solution and runs the tests on every push to `master` and every pull request. Failed tests and code coverage are reported on the pull request and in the run's summary.

### Running the tests
```
dotnet test --project Tests/TBS.Tests.csproj
```
Add `--coverage --coverage-output-format cobertura` to also measure code coverage. Visual Studio's Test Explorer runs them too.

Test data comes from the game itself: `Units.xml`, the maps in `Content/Maps` and the `.resx` files are copied next to the tests.

## Update 2026-12-01: CI gates
* A pull request into `master` can only be merged once the **Build and test** check passes. That check fails if the solution doesn't build, if any unit test fails, or if code coverage drops below the minimum.

### Code coverage
* CI measures line coverage of the **game logic**: the `TBS.Core`, `TBS.UI` and `TBS.AI` assemblies, without the UI's screens and screen management (`TBS.UI.Screens`, `TBS.UI.ScreenManagement`: menus and drawing, which need a running game) and without code marked `[ExcludeFromCodeCoverage]` (graphics calls and the MonoGame host).
* The minimum is **95%**, set by `MINIMUM_LINE_COVERAGE` in `.github/workflows/ci.yml`. Raise it as coverage improves.
* Each CI run shows the coverage overall and per class, as notices on the pull request and in the run's summary.

To see coverage locally:
```
dotnet test --project Tests/TBS.Tests.csproj --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory TestResults
```
Then open `TestResults/coverage.cobertura.xml` in a coverage viewer (for example the [ReportGenerator](https://github.com/danielpalme/ReportGenerator) tool), or run `./.github/scripts/report-coverage.ps1 -ResultsDirectory TestResults` in PowerShell for the same summary CI prints.

## Update 2026-12-02: FPS and debug overlay options
* The battle screen's frame rate and debug information (memory, camera position, path length) are now hidden by default. Turn them on with **Options → Show FPS** and **Options → Debug information**; both choices are saved with the other settings.
* During a battle, **F3** shows or hides the frame rate and **F4** shows or hides the debug information. These keys change the same saved settings as the Options page.

## Update 2026-12-02: The map fills the window
* The battle map and the map editor scale up to fill the window, keep their proportions and stay centred. The map is rendered at the next whole-number scale with sharp pixels and then resized, so the pixel art stays crisp at any size (`BoardView`, `Screens/BoardRenderer.cs`).
* Maps are never shrunk below their normal size: a map that doesn't fit scrolls with the arrow keys, and the camera stops at the map's edges.
* The battle HUD is in bars along the top (day and each player's money, wrapping onto more rows in a narrow window) and the bottom (tile information, frame rate, debug information), so it never covers the map (`HudLayout`). The context menu stays at normal size next to the tile it was opened on, and is kept inside the window.
* The window can be resized by dragging its edges; the map re-fits straight away, and the size is remembered for the next run.

## Update 2026-12-02: Settings saved per user
* Settings are now saved per user in `%LOCALAPPDATA%\TBS\settings.xml`, so they survive rebuilding or reinstalling the game and work when the game folder isn't writable. On first run, settings from older versions (`Content\Settings\GeneralSettings.xml` in the game folder) are copied over.
* Settings are written to a temporary file that then replaces the old one, so a failed save never leaves a half-written file. If saving fails, the game says why. A settings file that can't be read is kept as `settings.xml.corrupt` and the defaults are used.
* The file records a format version (`Version`). When the format changes, raise `GeneralSettings.CurrentVersion` and convert older files in `UpgradeFrom` (see `Settings/SettingsBase.cs`).
* The window reopens at the size and position it had when the game was closed. If that position is no longer on a monitor (for example after a second monitor was unplugged), the window is moved onto the main display.
* **Options → Reset to defaults** (with a confirmation) puts every option back to its default, including the language and window size.

## Update 2026-12-03: The map editor can edit and save maps
* **Main Menu → Map Editor → Load / New map** opens a map with a tool palette along the bottom, and the map fitted above it:
  * **Terrain:** click or drag to paint the selected terrain.
  * **Buildings:** place headquarters, cities, factories, ports and airports. **Owner** (click to cycle) picks neutral or a player.
  * **Units:** place any unit for a player. **HP** sets its starting health (click to lower, right-click to raise).
  * **Erase:** removes a tile's unit, then its building.
  * Hover an item to see its name. A `*` after the map name means there are unsaved changes.
* **Esc** opens the editor menu:
  * **Save:** checks the map first. Errors stop the save: a player without exactly one headquarters, a headquarters with no owner, a unit on terrain it can't stand on, or an unusable name. Warnings ask first, for example a player with no factory and no units. The file is replaced safely.
  * **Players:** 1–4 players and each player's colour (Enter/Right next, Left previous). Removing players asks before removing their units.
  * **Resize map:** 5–30 by 5–20 tiles, keeping the top-left corner. It asks before removing anything outside.
  * **Quit editor:** asks first if there are unsaved changes.
* Units now come in all five player colours (red, blue, yellow, green, grey), in battles too. Colours 3–5 are generated from the red sprites until there is art (#26).
* Menus support **Left/Right** on entries with a value.
* Code:
  * `MapDocument` is the editable map; `ToLines` writes the map format and `ToMap` makes a drawable map.
  * `MapChecks` runs the save checks.
  * `EditorTools` holds the tool state and click-and-drag strokes; `EditorPalette` lays out the palette.
  * `MapStore.Save` validates, then writes a temp file and replaces the old one.
  * `UnitColours` makes the extra unit colours.
  * All of these are unit-tested.

## Update 2026-12-05: The AI buys units
* AI players now buy units with their factories, ports and airports (#23). Before, they never did, even with plenty of money. After moving its units each turn, the AI decides what to buy at each free production building, while its money lasts:
  * If it can afford the most expensive unit its free buildings make, it buys the most expensive unit there.
  * If it has no units: land units when an enemy can capture its headquarters or has land units. Otherwise air, then sea, to match the enemies; otherwise land.
  * If it has units: whichever of land, air or sea the enemies (all together) have more of. When it isn't outnumbered, it saves its money.
  * It buys the most expensive affordable unit of that kind the building makes. If the building can't make that kind, it tries land, then any unit.
  * Between units of the same price, it prefers the one with the highest attack, then the one that can take the most hits, then the one that moves furthest.
    * Attack is the average damage the unit's best weapon does to every unit type. Hits are 100 ÷ the average damage it takes from the units that can hurt it. Both come from the damage chart.
    * With today's data: Mech over Bike, Flare over Rig, Anti-Air over Tank, Medium Tank over Missiles, Bomber over Fighter.
  * New units wait until the next turn, like the player's.
* The rules live in a new **`TBS.AI`** library (`AI/`), which has no game or MonoGame types:
  * Decisions implement `IDecision<TRequest, TResponse>` and are created by name through `DecisionFactory`.
  * The game carries their responses out with a `DecisionHandler<TResponse>`: `PurchaseHandler`, used by `AIPurchasing`.
  * The CI coverage gate includes `TBS.AI`.
  * Loading the rules from a JSON file is planned in #31.

## Update 2026-12-05: Code conventions and tidier files (refactor 1 of 4)
First part of the project reorganisation (#34, #35). It changes nothing for players.
* **`Directory.Build.props`** holds the settings every project shares: product, neutral language, and `InternalsVisibleTo` for the tests.
* **`.editorconfig`** records the code style: tabs, CRLF, a UTF-8 BOM, `System` usings first, and namespaces that match folders. Visual Studio, Rider and VS Code apply it automatically.
* **One type per file.**
  * `TBS.AI`'s `Purchase.cs` is split into `UnitCategory`, `PurchasePriority`, `UnitOption`, `UnitCounts`, `PurchaseRequest` and `PurchaseResponse`.
  * 13 more types moved to their own files in the game.
  * `Unit.MoveType` / `UnitType` / `Weapon` are now top-level `MoveType` / `UnitType` / `Weapon`. `HudLayout.TopBar` is `HudTopBar`, and `Languages.Language` is `Language`.
* **English names:** `Souris` → `MouseInput`, `Clavier` → `KeyboardInput`, `GameStateManagementGame` → `TbsGame`.
* **No more global `Static.Game`:**
  * The Options screen receives the game.
  * `GameActivity` receives the game.
  * `TbsGame` sets up the shared mouse and keyboard input when it starts.

## Update 2026-12-05: Graphics kept out of the game rules (refactor 2 of 4)
Second part of the project reorganisation (#34, #36), preparing the split into separate rules and UI projects (#37). Nothing changes for players, except that the map editor's road icon now has plains under it, like roads on the map.
* **`Terrain`** no longer holds a sprite, and `GameData` no longer loads textures. The new **`TerrainSprites`** loads a sprite per terrain type. It also knows what shows through see-through terrain (roads over plains, bridges and mist over water), a rule that used to be repeated in three places.
* **`Unit`** no longer inherits `Drawable` (removed). The new **`UnitAnimations`** keeps each unit's slide to its new tile.
* **`Sprite`, `UnitColours` and `UnitSheets`**, and the unit sprite file names (now `UnitSpriteFiles`), live in `Rendering/` (`TBS.Rendering`).
* **Valid unit types** (editor palette, map checks) come from the unit data (`UnitCreator.IsKnown`/`Types`) rather than from sprite names.
* **`ArchitectureTests`** fails the build if a game rule uses graphics, content loading or raw input types, or our own drawing and input types.

## Update 2026-12-06: Separate projects for the rules and the game (refactor 3 of 4)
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

## Update 2026-12-06: A public API for the rules (refactor 4 of 4)
Last part of the project reorganisation (#34, #38). Nothing changes for players.
* **`TBS.Core` has a public API.** Types and members are `public` only when `TBS.UI` uses them (or a public signature exposes them); everything else is `internal`. `TBS.UI` no longer sees `TBS.Core`'s internals.
  * Test-only seams, such as the constructors taking `IFileSystem`, are `internal`; the tests still see them through `InternalsVisibleTo`.
  * The generated `Strings` class is public, since the UI shows these strings too.
* **`TBS.AI`** works the same way, judged by what the game uses. `PurchasePriority`, the response factories and the request helpers are now `internal`.
* **`TBS.UI`**, the executable, has only `internal` types.
* **`private protected`** replaces `protected` where only same-project subclasses need a member (`SettingsBase.UpgradeFrom`, `DecisionResponse`'s constructor, `Player`'s setters). `DecisionHandler` keeps `protected`: `PurchaseHandler` derives from it in `TBS.Core`.
* **XML docs:** `TBS.Core` and `TBS.AI` generate a documentation file, and the build warns about undocumented public members (CS1591). Every public type and member is documented, and the build has no warnings.
* `Node` (path search) has its own file.

## Update 2026-12-07: Units can carry other units
Some units can now carry others (#41).
* **Boarding:** move a unit onto a friendly carrier that takes its type and choose **Board**. The unit leaves the map, and it moves (and is lost) with its carrier.
  * A message explains when it can't board: the carrier has no room left, or the unit carries units itself (only empty units can be carried).
* **Dropping:** a carrier with units aboard has a **Drop** entry where it ends its move. The units land on free tiles they can stand on, up to two tiles away (diagonals count as one), nearest first.
  * Units that don't fit stay aboard, and a message says how many.
  * Dropping ends the carrier's turn, and dropped units can't act until the next turn.
* **A gold number** at the bottom left of a carrier shows how many units it carries.
* **Who carries what** (room / what it takes):
  * Recon: 1 / Infantry, Mech.
  * Rig: 4 / Infantry, Mech.
  * Transport Copter: 4 / land units up to Medium Tank, plus Artillery and Anti-Tank (no War Tank, Rocket Truck, Missile Truck or Rig).
  * Gunboat: 2 / Infantry, Mech.
  * Carrier: 8 / aircraft and helicopters.
  * Lander: 4 / the same land units as the Transport Copter, plus the War Tank.
  * Sizes: Infantry, Mech, Bike and Flare take 1; Recon, Anti-Air, Tank, Anti-Tank and most aircraft take 2; Medium Tank, Artillery and Battle Copter take 3; War Tank and Transport Copter take 4; Bomber takes 6.
* **The Rig** now has a machine gun, as strong as Infantry's.
* **Renamed:** Rockets is now the **Rocket Truck**, and Missiles the **Missile Truck** (in French, *Camion lance-roquettes* and *Camion lance-missiles*). Maps that place them use the new names.
* **Units.xml** has three new optional attributes: `CarrySize` (default 1), `CarryCapacity` (default 0) and `CanCarry` (unit names, comma-separated). The file is checked when the game starts, with a clear error for a missing or invalid value.
* In code, each unit type's data is now a `UnitDefinition`, read once from Units.xml, and a unit is created from it.
* The AI doesn't use transports yet.

## Update 2026-12-08: Cruise Missile
A new air unit, the **Cruise Missile** (#52), built at the Factory for 14,500.
* It moves **10** tiles and can hit every unit: ground and sea units as hard as the Bomber does, aircraft as hard as the Fighter does. Its range is 1.
* **One shot:** it is destroyed once it has hit something. Moving, waiting and being next to enemies don't use it up.
* **Fragile:** any unit that can fire and has it in range destroys it at once, whatever the damage chart says, and it never fires back. Units without a weapon (Transport Copter, Lander and so on) can't touch it. The idea is that the missiles are moved around in the open.
* **Submarines carry it:** up to 4 Cruise Missiles each (board and drop as for other carriers). Nothing else carries it.
* **The AI** buys it like other units. It only fires it at a target worth at least half the missile's price, choosing the one where it destroys the most value (damage × the target's price).
* **Placeholder art:** a white missile with team-coloured fins and an animated exhaust, to be replaced by proper sprites.
* **Units.xml** has two new optional flags for this: `DestroyedAfterAttacking` and `DestroyedWhenAttacked`.

## Update 2026-12-07: Menus work with the mouse
Menus and message boxes can now be used with the mouse as well as the keyboard (#24).
* **Menus:** the main menu and its sub-menus, the pause menu (Esc during a game) and the map editor's menus. Moving the mouse over an entry highlights it, and a left click chooses it, like Enter.
  * On entries with a value (language, resolution, map size, players and so on), a click steps to the next value, as Enter does. The arrow keys still step both ways.
  * A mouse that isn't moving doesn't steal the highlight from the arrow keys.
* **Message boxes** have buttons: **OK** and **Cancel** for questions such as "quit?", and **OK** for messages. Enter and Esc still work. The end-of-game box's OK button returns to the main menu.

## Update 2026-12-08: Defend, Recon capturing, and the AI using transports
* **Defend replaces Wait** (#51). A unit that stays put can **Defend**, and a unit that moves can **Move and defend** (plain **Move** still just moves). Defending lasts until its player's next turn, and a gold shield shows in the unit's top-left corner. While defending:
  * Attacks on it do 10% less damage.
  * It fires first at an attacker it can reach, so the attacker hits back weakened, or not at all if it's destroyed. It doesn't fire a second time. Attackers out of its reach (Artillery, for example) get no first shot and no counter-attack.
  * A Cruise Missile attacking a defending unit is shot down before it hits.
  * The AI defends whenever a unit doesn't attack or capture.
* **The Recon can capture buildings** (#45), like Infantry, Mech and Bike. In the information box at the bottom left, a small flag after a unit's name shows that it can capture.
* **The AI uses transports** (#47):
  * A unit that can capture but has nothing to capture within two turns' walk (or only across water) boards a carrier it can reach.
  * Loaded carriers head for the nearest building to capture and drop their passengers within three tiles of it.
  * Empty carriers go to fetch waiting units.
  * When units are waiting and no carrier can take them, the AI buys the cheapest carrier for them that it can afford (often a Recon or Rig at a Factory).

## Update 2026-12-08: Animated water, shores and forests
The sea, beaches, reefs and rough sea now animate, and so do forests (#44). Each has three frames, shown 0.4 s each, and every tile of a type moves together.
* **Water:** the wave pattern drifts sideways, and the white foam along coasts and beaches sparkles.
* **Forests:** the light leaves shift slightly, like a breeze.
* The frames were made from the existing tiles; the first frame is the original art. Rivers and bridges don't animate yet.
