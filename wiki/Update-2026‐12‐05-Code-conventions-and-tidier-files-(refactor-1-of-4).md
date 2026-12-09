_Update 2026-12-05: Code conventions and tidier files (refactor 1 of 4)_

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

[Back to the update notes](Home#update-notes)
