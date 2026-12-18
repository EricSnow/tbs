_Update 2026-12-18: Choose which units a map allows_

* The map editor's menu (Esc) has a new **Allowed units** entry: every unit in the game with a checkbox. Factories, ports and airports only offer the units that are ticked, to you and to the computer.
* **Allowed means "can be bought".** A unit you place on the map stays there even if it isn't allowed, so a map can start with a unit nobody can replace.
* Everything is allowed until you untick something, so your maps and the maps that come with the game play as before.
* At least one unit must stay ticked: the screen says so and stays open otherwise.
* Saving a map now checks more:
  * **It can't be saved** when no unit is allowed, or when a player starts with no unit and no building that makes an allowed one, because they would lose at once. The second was only a warning, and only looked at factories; ports and airports now count too.
  * **It warns you** when no allowed unit can capture (the map might not be winnable), when a type of building on the map makes nothing that is allowed, and when a unit on the map isn't allowed. You can still save.
* Saved games remember which units the map allows. Games saved before this update still load, with every unit allowed, but older versions of TBS can't open games saved by this one.
* In code: `UnitCatalog.AllowingOnly` makes a catalogue whose `GetPrices` leaves out the other units, so the build menu, `AIPurchasing`, `AITransport.BuyCarrier` and `Player.GetEliminationReason` follow it without knowing about it. Map files have an optional `allowed:Infantry;Tank` line (see `Map`), written only when something isn't allowed, so units added to the game later are allowed on the other maps. `MapDocument.SetAllowed` changes it, `MapChecks` has the new checks, and saved games are now format version 2 (`allowedUnits`, see `SAVE_FORMAT.md`). The screen is `MapUnitsScreen`, laid out by `ChecklistLayout`.

[Back to the update notes](Home#update-notes)
