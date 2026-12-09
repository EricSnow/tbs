_Update 2026-12-05: Graphics kept out of the game rules (refactor 2 of 4)_

Second part of the project reorganisation (#34, #36), preparing the split into separate rules and UI projects (#37). Nothing changes for players, except that the map editor's road icon now has plains under it, like roads on the map.
* **`Terrain`** no longer holds a sprite, and `GameData` no longer loads textures. The new **`TerrainSprites`** loads a sprite per terrain type. It also knows what shows through see-through terrain (roads over plains, bridges and mist over water), a rule that used to be repeated in three places.
* **`Unit`** no longer inherits `Drawable` (removed). The new **`UnitAnimations`** keeps each unit's slide to its new tile.
* **`Sprite`, `UnitColours` and `UnitSheets`**, and the unit sprite file names (now `UnitSpriteFiles`), live in `Rendering/` (`TBS.Rendering`).
* **Valid unit types** (editor palette, map checks) come from the unit data (`UnitCreator.IsKnown`/`Types`) rather than from sprite names.
* **`ArchitectureTests`** fails the build if a game rule uses graphics, content loading or raw input types, or our own drawing and input types.

[Back to the update notes](Home#update-notes)
