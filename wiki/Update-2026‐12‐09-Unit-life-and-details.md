_Update 2026-12-09: Unit life and details_

Units' life and stats are easier to see (#33).
* **Life on the map** is always shown in each unit's bottom-right corner, **10** for a new unit. Before, it only appeared once the unit had been damaged.
* **The information box** (bottom left) now lists details to its right, for any unit under the cursor, yours or an enemy's:
  * **Life:** now / full, for example `Life 7/10`, plus "defending: 10% less damage" while it defends.
  * **Movement:** tiles per turn, for example `Move 6`.
  * **Weapons:** with the main weapon's ammo left when it can run out, for example `Tank gun (9), Machine gun`, or `No weapons`.
  * **Range:** for example `Range 1`, or `Range 2–3` for Artillery and other indirect units.
* Gas and vision aren't shown, because the game doesn't use them yet.
* In code:
  * `UnitDetails` (in `TBS.Core`) builds the lines.
  * `Unit.ShownLife` is life as players see it.
  * `LifeLabel` places the two digits of "10".
  * Weapon names and labels are in English and French.

[Back to the update notes](Home#update-notes)
