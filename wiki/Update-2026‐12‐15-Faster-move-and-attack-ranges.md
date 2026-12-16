_Update 2026-12-15: Faster move and attack ranges_

Selecting a unit and the AI's transports take much less work, so large maps with many units stay smooth (#93). The ranges shown and the AI's moves are the same as before.
* **How much faster:** on a 60×60 test map, selecting each of its 80 units once took about 1.7 s in total before and about 0.02 s after (without code coverage, on a Linux machine, not in the game).

In code:
* `GameSession.ComputeMoves` and `ComputeAttacks` use `MovementRange`: one flood fill per unit selected, instead of one A\* search per tile around it, twice. Enemies in range are looked up by tile instead of scanning the units list for each one.
* `AITransport` uses it too, to decide who wants a lift, which carrier is in reach and where a carrier can go. `CarrierInReach` takes the reach `PlayerAI` has already worked out for the unit. Nothing is kept for the whole AI turn, because each unit that plays changes where the others can go.
* `UnitDetailsCache` keeps the information box's lines between frames. They are built again only when the unit under the cursor, its life, defence or ammo, or the language changes.
* `GameSessionRangeTests` checks that the ranges match a path search per tile for every unit type, and `PlayerAIPerformanceTests` fails if selecting 80 units on the 60×60 map takes more than a second.
* A\* is still used where the path itself matters: the player's move preview, and the AI heading for a building or the enemy headquarters.

[Back to the update notes](Home#update-notes)
