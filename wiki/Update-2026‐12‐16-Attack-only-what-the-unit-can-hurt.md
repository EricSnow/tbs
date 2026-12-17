_Update 2026-12-16: Attack only what the unit can hurt_

"Attack" is now offered only where it can do something (#112). Before, it could use up a unit's turn for nothing.
* **Enemies the unit can't hurt** are no longer highlighted or attackable: a Fighter can't choose a Tank, nor an Infantry a Bomber. Before, such an attack did no damage, and the enemy could still shoot back.
* **Out of ammo:** a unit without a second weapon, such as a Gunboat, can't attack until it is resupplied.
* **The unit's own tile** no longer offers "Attack", which did nothing there. Click the enemy to attack it.
* **Still allowed:** an attack by a nearly destroyed unit, even if its damage rounds down to 0.

In code:
* `Unit.CanHurt` holds the rule: the unit can fire, and the weapon it would use works on the target (or any attack destroys it, like the Cruise Missile). `Attack`, the damage forecast and `GameSession.ComputeAttacks` all use it.
* `GameSession.HasTargetInRange` is gone, since only the own-tile menu used it.

[Back to the update notes](Home#update-notes)
