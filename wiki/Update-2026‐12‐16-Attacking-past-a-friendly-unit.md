_Update 2026-12-16: Attacking past a friendly unit_

A unit now attacks only from its own tile, or from a free tile it can reach (#110). Before, attacking past a friendly unit that hadn't moved yet could leave two units on one tile, or take the attacker further than it can move.
* **Going round a friend:** the attacker stops on a free tile next to the enemy: the one you steer the path to, or else the cheapest to reach. It can still pass through friendly units.
* **No free tile in reach:** the enemy isn't highlighted and "Attack" isn't offered until the friendly unit moves away. The ranges shown when you point at or right-click a unit still count friendly units' tiles.
* **Enemies on terrain the attacker can't enter,** such as a Battle Copter over the sea: the attacker now moves next to them first. Before, it stayed where it was and lost its turn.
* **The AI** no longer gives up an attack because a friendly unit stands on the first tile it looks at: it uses the next free one.

In code:
* `MovementRange.CanStopOn` holds the rule. `GameSession.ComputeAttacks`, the attack path and the AI's `Unit.InExtandedRange` all use it.
* `GameSession.TileToAttackFrom` gives the tile for both `AttackAction` and the damage forecast, so they always agree. `UpdateMovePath` replaces a path to an enemy that doesn't end on a valid tile.

[Back to the update notes](Home#update-notes)
