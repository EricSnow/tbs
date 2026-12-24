_Update 2026-12-23: Buildings only make units that can stand there_

A building can be on any terrain in the map editor, even where its units can't go: a Port on plains, for example. The game crashed when you selected a ship built there. That no longer happens (#173).
* **Building units:** the menu only offers units that can stand on the building's tile. A Factory on a mountain makes Infantry, but no Tanks. A Port on plains makes nothing.
* **The AI** doesn't buy units at a building where some of its units couldn't stand.
* **Map editor:** saving such a map shows a warning with the building's position. You can still save it. For a Port, paint a sea bridge under it, as on the game's own maps: ships can sail in, and your other units can still walk in to capture it.
* In code:
  * **`UnitCatalog.GetPrices`** can take the terrain a building is on, and `UnitDefinition.CanStandOn` says whether a unit can be there.
  * **`AStar`** always knows the tile the unit starts from, so a unit that a hand-edited map file puts on the wrong terrain can leave it.

[Back to the update notes](Home#update-notes)
