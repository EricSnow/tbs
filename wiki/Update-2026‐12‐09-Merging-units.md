_Update 2026-12-09: Merging units_

**Merge** now works (#49). Before, choosing it did nothing.

* **When it's offered:** when you move a unit onto a damaged friendly unit of the same type, as long as neither unit carries other units. It isn't offered onto a unit at full life, and no longer onto an enemy of the same type.
* **Life:** the two units' life is added together, up to full.
* **Refund:** life over full is refunded at the unit's price per 100 life points. For example, a 70-life Infantry joining a 60-life one wastes 30 points, so you get back 30% of 1,500, which is 450.
* **Ammo and gas:** they are added together, even past the starting amounts, but never beyond the largest value the game can store. Weapons that never run out stay that way.
* **After merging:**
  * The merged unit is done for the turn, and isn't defending.
  * If the moving unit was capturing a building, that capture stops. If the unit it joined was capturing one, it carries on.
* The AI doesn't merge units yet.
* In code: `Unit.CanMergeInto` and `Unit.MergeInto`, used by `GameSession`.

[Back to the update notes](Home#update-notes)
