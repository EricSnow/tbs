_Update 2026-12-15: Typed building types and tile positions_

Nothing changes for players: maps, rules and the AI work as before (#92).
* **Building types are an enum**, `BuildingType`, instead of text such as `"Factory"`, so a typo no longer compiles. Its values are the type numbers in map files, which stay the same.
* **Tile positions are whole numbers** (`Point`) everywhere in `TBS.Core`, instead of `Vector2`. The screens turn them into `Vector2` only to draw. A test keeps `Vector2` out of the game rules.
* **`Units.xml`:** a unit with an unknown `Building` is now an error when the game loads the units; before, nobody could buy it and nothing said why. A name starting with `!`, such as `!Carrier`, still means that no building makes the unit.
* `TBS.AI` still gets building types as text, because it doesn't use game types. `AIPurchasing` and `PurchaseHandler` convert them.

[Back to the update notes](Home#update-notes)
