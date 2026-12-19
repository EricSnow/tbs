_Update 2026-12-19: One object for the battlefield_

Nothing changes for players: units move, attack and drop their passengers as before, and the AI makes the same choices (#134).
* **`Battlefield`** (in `Core/Maps`) holds a game's terrain, buildings and units, and answers questions about them: whether a tile is on the map, what stands on it, and which buildings there are. It has no rules, and knows nothing about turns.
* **`GameSession` creates it.** `Unit`, the AI classes and the path searches take it instead of the terrain, the buildings and the units one by one. A rule that needs one more fact about the map no longer changes every method on the way to it.
* **`TileDistance`** names the two ways of measuring distance. `Steps` counts a diagonal as two tiles, for moves and attacks. `Around` counts it as one, for dropping units from a carrier.

[Back to the update notes](Home#update-notes)