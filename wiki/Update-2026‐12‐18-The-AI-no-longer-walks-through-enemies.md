_Update 2026-12-18: The AI no longer walks through enemies_

* **The bug:** AI units on their way to your headquarters could walk straight through your units, which a player's units can never do. A line of units across a bridge or a pass didn't hold them back. The whole-game tests (#119) found it on four of the bundled maps.
* **Now:** an AI unit heading for your headquarters stops on the last free tile before the first enemy in its way, and defends there. If it's already next to that enemy, it stays put and defends. It still attacks first when it can hit something in reach, as before.
* **Not yet:** the AI doesn't look for a way round a blocked path. It waits in front of the blocker instead. That would be a new behaviour, for its own issue.
* **In code:** `PlayerAI.PlayUnit` still searches for its path to the enemy headquarters through enemies, so it knows which way to go, but cuts the path at the first tile an enemy stands on (`AStar` node `Occupied`). New tests in `PlayerAITests`: `Think_AnEnemyInTheWay_StopsBeforeIt` and `Think_AlreadyNextToAnEnemyInTheWay_StaysPut`.

[Back to the update notes](Home#update-notes)
