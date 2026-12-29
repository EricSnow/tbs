_Update 2026-12-28: Fog of war_

Every game used to show the whole map, so there was nothing to scout and no surprise to fear. Fog of war is now an option when starting a game (#153, in two parts: the rules in #185 and the game in #186).
* **The option:** "Fog of war: Off" on the Play screen, after the map; choose it to switch it on. It is off unless you do, and a saved game remembers it.
* **What you see:** the tiles within sight of your units (and your team mates' units), counted like attack range, and your own buildings. The Recon sees furthest, 5 tiles. Tiles out of sight are drawn darker, and the enemy units on them aren't shown.
* **Hiding:** an enemy in a wood, ruins, mist or a reef is only seen from the next tile. Aircraft can't hide.
* **Always shown:** the terrain, and every building with its owner, so you know when you lose one.
* **Nothing gives a hidden unit away:** move and attack ranges, the path preview, the menus, the attack forecast, the tile info box and the ranges shown under the cursor or with the right button all treat its tile as empty.
* **Ambush:** a unit whose route runs into a hidden enemy stops on the last tile before it, and its turn ends.
* **The AI still sees everything**, and the option says so. During its turn you keep your own view: you only see its units move where your units can see them.
* **Two people on different sides** (from a saved game for now; choosing people and the computer comes with the hot seat, #178): between their turns the screen shows only "Player 2: press a key or click when you are ready", so neither sees what the other's units see.
* In code:
  * **`Visibility`** (`TBS.Core.Session`) works out what a side sees. **`GameSession`** has `IsFoggy`, `Viewer` (the person looking), `VisibleUnitAt` and `ViewerSight`; everything that tells a player something uses `SeenBattlefield`, and `MoveSelectedUnit` applies the ambush rule for every action that moves a unit.
  * **Saved games** have an optional `fog` field and version 3 (`SAVE_FORMAT.md`).
  * **`TBS.UI`:** `BoardFog` (which tiles to darken and which units to draw, made once per frame), `FogOption` (the Play screen's choice) and `TurnHandover` (when to hide the map between turns), all tested. `BoardInteraction`, `HoverRanges` and `UnitSlide` use only the units the player sees.
  * **The whole-game tests** also play every bundled map with fog.

[Back to the update notes](Home#update-notes)
