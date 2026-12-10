_Update 2026-12-09: Faster AI turns on large maps_

The AI plans its moves much faster, so its turns no longer slow down on large maps or with many units (#12). It makes the same moves as before.
* **How much faster:** on a 60×60 test map with 92 units, one AI turn took 24–45 s before and about 1 s after (on the CI machine, with code coverage turned on).
* **Nothing else changes for players:** the AI still captures, heals, attacks and advances the same way, and the move preview works as before.

In code:
* `TBS.Core.Pathfinding.MovementRange` works out the cost of reaching every tile from a unit with one flood fill (Dijkstra), following the same rules as `AStar.FindPath`: no impassable tiles, no passing through enemies (but a unit can end on one), and passing through friends. A test checks its costs match A\* on every tile of a mixed board.
* `Unit.InExtandedRange` and `PlayerAI.Think` use one fill per unit instead of one A\* search per tile in reach, for every enemy. Tiles are checked in the same order, so the same tile is picked.
* `TBS.Core.Pathfinding.UnitsByTile` finds the unit on a tile without scanning the units list. `MovementRange` and `AStar` use it, so building a search costs O(units) instead of O(tiles × units).
* A\* is still used to advance towards the enemy headquarters, for `AITransport` and for the player's move preview.
* `PlayerAIPerformanceTests` plays one AI turn on the 60×60 map and fails if it takes more than 10 seconds.

[Back to the update notes](Home#update-notes)
