_Update 2026-12-30: Veteran units_

Experience now counts (#210). A unit that destroys enemies becomes a veteran and fights a little better, so a Tank that has survived three battles is worth keeping alive: retreat it, repair it, merge it rather than trade it away.
* **Ranks:** a unit gains a rank each time it destroys an enemy unit, in its own attack or when it fires back (defending units that fire first count too), up to rank 3. Every unit starts at rank 0, bought ones included.
* **The bonuses:** rank 1 does 5% more damage and takes 5% less; rank 2, 10% and 10%; rank 3, 20% more and 15% less. They apply on top of everything else (the damage chart, life, terrain, defending), and the damage forecast includes them.
* **Shown:** the information box says a veteran's rank after its life, for example "Life 8/10, rank 2".
* **Merging** keeps the higher rank of the two units. A Cruise Missile is gone once it hits, so it never keeps one; shooting one down counts as destroying an enemy.
* **Taking back a move** takes back the rank it gave.
* **The AI** gains ranks the same way, and its attack choices take them into account. It doesn't yet try harder to keep its veterans alive (#176).
* **Tuning:** the bonuses and the number of ranks are in `Content/Ranks.json`, explained in a comment at its top. An empty list turns ranks off.
* In code:
  * **`Ranks.json`** is read by `RanksReader` into `Ranks` (one `RankBonus` per rank), loaded by `UnitCatalog` with `Units.json` and `DamageChart.json`.
  * **`Unit.Rank`** rises in `Unit.Attack` for the unit that destroyed the other; `Unit.Hit` raises the damage by the attacker's rank and cuts it by the target's, so `Damage`, `Forecast` and `Attack` agree. `UnitState` keeps it for taking back moves.
  * **Saved games** are now version 4, with a `rank` for each unit (see `SAVE_FORMAT.md`); older files load with every unit at rank 0, and a rank above the highest in `Ranks.json` loads as the highest.

[Back to the update notes](Home#update-notes)
