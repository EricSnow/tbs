_Update 2026-12-19: Units slide along their route_

A unit that moves now slides from tile to tile along the way it takes, instead of in a straight line to its new tile (#148). A Tank that goes round a mountain range no longer seems to drive across it, and a unit that goes round an enemy no longer seems to pass through it.
* **Your units** follow the path you drew with the cursor, also when they move and attack.
* **The AI's units** follow the cheapest way to where they stopped. When several ways cost the same, it shows one of them.
* **Moves take as long as before,** so a unit that goes further slides faster. Only the picture changes, not the rules.
* In code:
  * **`MoveRoute`** finds the tiles between a unit and where it goes. `AIStep.Path` holds them for the AI's units, and `GameSession.PathFor` gives them for the player's.
  * **`UnitSlide`** carries the path, and `UnitAnimations` moves the unit along it.
  * **The whole-game tests** check every AI unit's path: from tile to tile, never through an enemy or over terrain the unit can't enter.

[Back to the update notes](Home#update-notes)