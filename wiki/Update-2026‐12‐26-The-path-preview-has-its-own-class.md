_Update 2026-12-26: The path preview has its own class_

Nothing changes for players: the arrow from a selected unit to the cursor steers, shortens and goes round friends as before (#180). One small fix comes with it: after you deselect a unit and select one again, the arrow shows at once, even if the cursor hasn't moved.
* **`MovePathPreview`** (in `Core/Session`) works out the previewed path and the tile a unit attacks from along it. `GameSession` makes one when a unit is selected and drops it when the selection is cleared, and passes `MovePath`, `UpdateMovePath`, `TileToAttackFrom` and `PathFor` on to it, so the screens don't change.
* **The 80-line `UpdateMovePath` is now named steps:** extend the path, shorten it until the rest is affordable, cut loops, or start again from the unit.
* **One search in `AStar`.** `FindPath` and `FindIntermediatePath` share it, with a different "stop at" condition.
* **`PathRules`** says which units a path may go through, in place of flags passed by position: `new PathRules { ThroughEnemies = true }` rather than `0, true, true`.

[Back to the update notes](Home#update-notes)
