_Update 2026-12-13: Units that start aboard a carrier_

* A map can now start with units aboard a carrier, for example a Lander loaded with tanks. They start the game ready to move, like every unit on the map.
* In the map editor, with the **Units** tool, click one of the owner's own carriers with a unit it carries to put that unit aboard, with the chosen life; each click adds one. When the carrier has no room left, the click does nothing. A unit it doesn't carry, or a click on another player's carrier, replaces the carrier as before. Choosing the carrier's own type changes its life and keeps what's aboard.
* **Erase** on a loaded carrier removes the last unit aboard first; once the carrier is empty, the next click removes it.
* A loaded carrier shows how many units are aboard in gold, opposite its life, as in the game. With the mouse over it, the caption next to the tabs lists what's aboard, e.g. `Lander: Tank, Infantry (8)` (a unit's life shows when it isn't full).
* Resizing the map or removing a player removes the units aboard with their carrier, and the warnings count them.
* Saving checks the cargo too: a unit its carrier doesn't carry, or more aboard than the carrier has room for, is an error.
* Map files: a unit aboard is a unit line on its carrier's tile ending in `,aboard`, written right after the carrier, e.g. `5,3,1,Tank,10,aboard`. Loading a map refuses a unit aboard with no carrier on its tile, or one that can't board it (wrong type, another player, no room). Older maps are unchanged, and older versions of the game skip these lines.
* In code: `MapDocument` holds the units aboard (`CargoAt`, `LoadUnit`, `CanLoad`, which applies the game's own `Unit.CanBoard` rule); `Erase` removes the last unit aboard first; `ToMap`, `ToLines` and `FromMap` carry the cargo. `Map.Parse` boards the `aboard` lines with `Unit.BoardAtStart`. `MapChecks` reports cargo errors. `EditorTools` puts the Unit tool's unit aboard when the carrier takes it. `CargoCaption` builds the editor's caption; new strings `Editor_Cargo`, `Editor_CargoUnit`, `Editor_CargoSeparator`, `MapError_NoCarrier`, `MapError_CannotBoard`, `MapCheck_CargoNotCarried` and `MapCheck_CargoNoRoom`, in English and French.

[Back to the update notes](Home#update-notes)
