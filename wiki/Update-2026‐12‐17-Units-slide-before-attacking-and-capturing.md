_Update 2026-12-17: Units slide before attacking and capturing_

Your units now slide to their new tile whenever an action moves them, as the AI's units already did (#120).
* **Attacking and capturing after a move** slide the unit there first. Before, it appeared on its new tile at once. A unit that is destroyed in the fight, boards a carrier or merges doesn't slide, because it has left the map.
* **Dropping units without moving the carrier** no longer stops the game from reacting for a second. The same goes for a drop that is refused because there is no room.
* In code:
  * **`BoardInteraction`** decides what a click on the battle map does: selecting, opening and closing menus, choosing an entry, deselecting and showing a unit's range. `GameplayScreen` only reads the mouse and draws.
  * **`ContextMenuLayout`** places the menu and its entries, for both clicks and drawing. **`ContextMenuLabels`** writes their texts.
  * **`UnitSlide`** holds the rule for when a unit slides, shared by the player's and the AI's units.

[Back to the update notes](Home#update-notes)
