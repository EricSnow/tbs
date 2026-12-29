_Update 2026-12-28: Take back your last move_

A misclick no longer costs you a unit's turn: you can take back the last thing you did (#224).
* **Take back last move** is a button at the bottom right of the battle screen. **Ctrl+Z** does the same. The button is faint when there is nothing to take back.
* **Everything counts as a move:** moving, attacking, capturing, merging, boarding, dropping and buying a unit. Damage, ammo, gas and money go back too. Attacks have no luck in them, so trying again gives the same result.
* **One move at a time:** you can take back the last move, not the ones before it. Several moves, and doing them again, may come later (#226).
* **Final:** ending your turn, and the move that ends the game. Nobody can take back another player's moves.
* **Fog of war:** a move that uncovers a hidden enemy is final, and so are the ones before it. Otherwise you could scout for free.
* In code:
  * **`GameSession.TakeBack`** and **`CanTakeBack`** are what the screen uses. `GameSession.Execute` remembers the board before each order that changes something.
  * **`BoardSnapshot`** holds what an order can change (players, buildings and units, and their order in the lists) and puts it back into the same objects. An order can change many of them at once, so this is simpler and safer than undoing each kind of order.
  * **`TurnHistory`** is the stack of snapshots. It keeps one; `GameSession.MovesToTakeBack` is the number to raise.
  * **The whole-game tests** take back about half of a random player's moves on every map, and check that the game is exactly as it was.

[Back to the update notes](Home#update-notes)
