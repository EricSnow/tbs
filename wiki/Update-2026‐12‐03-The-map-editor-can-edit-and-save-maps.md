_Update 2026-12-03: The map editor can edit and save maps_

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

[Back to the update notes](Home#update-notes)
