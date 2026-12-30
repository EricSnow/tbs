_Update 2026-12-30: Repairs cost money_

Healing on a building is no longer free (#208). As in Advance Wars, keeping a damaged army alive now costs funds you could spend on new units.
* **The price:** a unit on a building that services it still gets back up to 2 life points a day, but each point costs a tenth of the unit's price. 2 points of a 7000 Tank cost 1400; 2 points of a 1500 Infantry cost 300.
* **Short of money:** if you can't pay for 2 points, the unit gets 1 if you can pay for that, and nothing otherwise. Your money never goes below 0. Units are repaired one after the other, so with little money the first ones get it.
* **Income comes first:** your buildings pay you at the start of your turn, then the repairs are taken from that.
* **Still free:** ammo and gas, on a building or from a Rig or a carrier.
* **The AI** pays the same way; it doesn't keep money back for repairs yet.
* In code:
  * **`Unit.Repair`** heals and takes the cost from the unit's player, at `Unit.PriceOf`: the rate `MergeInto` already used to refund life over full. `Unit.Heal` is gone.
  * **`GameSession.PassTurn`** resupplies before planes crash, as before, then pays the income (`Player.NextTurn`), then repairs.
  * Saved games don't change.

[Back to the update notes](Home#update-notes)
