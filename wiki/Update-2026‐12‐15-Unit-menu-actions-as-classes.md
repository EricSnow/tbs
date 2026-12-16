_Update 2026-12-15: Unit menu actions as classes_

Nothing changes for players: the same menus, in the same order, doing the same things (#91).
* **Each action in a unit's menu is its own class** in `TBS.Core.Session.Actions`: `AttackAction`, `CaptureAction`, `MoveAction`, `DefendAction`, `MoveDefendAction`, `BoardAction`, `MergeAction` and `DropAction`. An `IUnitAction` has an ID, its text, whether a menu offers it, and what it does.
* **`UnitActions`** lists them, in menu order. `GameSession.MenuForSelectedUnit` and `GameSession.Execute` look actions up there instead of going through `if`/`else` chains. "Cancel", "End turn" and buying a unit stay in `GameSession`, since the selected unit doesn't do them.
* **`UnitActionContext`** is what an action sees: the game, the selected unit, the tile and what stands on it.
* **To add an action:** write its class, add it to `UnitActions`, and give it an ID in `GameSession` and a text in `Strings.resx` and `Strings.fr.resx`. An action on a new kind of tile also needs a menu context in `UnitActionContext`.
* `DisplayNames.Action` gives the text of any menu entry, replacing a `switch` in the gameplay screen.

[Back to the update notes](Home#update-notes)
