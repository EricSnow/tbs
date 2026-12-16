_Update 2026-12-15: Damage forecast and range overlays_

You can see what an attack will do before you choose it, and how far any unit can go (#94).
* **Damage forecast:** with a unit selected, pointing at an enemy it can attack shows, for example, `You deal 49%, take 29%` above the enemy. It stays there while the menu is open.
  * The numbers are the life each unit will lose, in percent of full life. They are exactly what the attack then does.
  * They count the terrain of both tiles (including the tile your unit attacks from, at the end of its path), a defending enemy firing first, and the counterattack.
* **Ranges on hover:** with no unit selected, pointing at any unit, yours or an enemy's, shows where it can move and what it can attack beyond that. Units that fire from a distance, such as Artillery, can't move and attack in the same turn: their attack range is from where they stand.
* Holding the right mouse button still shows a unit's whole attack range, as before.
* In code:
  * `Unit.Forecast` works out an attack without changing the units, with the same weapon choice and damage calculation as `Unit.Attack`. A test compares the two for every pair of unit types.
  * `GameSession.ForecastAt` gives the forecast for a tile, from the tile the attack will be made from.
  * `HoverRanges` (in `TBS.UI`) decides when to show the ranges, and works them out only when the unit under the cursor changes.
  * `BoardView.LabelAbove` places the forecast inside the window.

[Back to the update notes](Home#update-notes)
