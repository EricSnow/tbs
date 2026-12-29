_Update 2026-12-26: The AI weighs what an attack costs it_

The AI used to attack whatever it could hurt most, wherever it stood (#176). It now weighs each attack in money, as a player would.
* **What the target is worth:** 50% of a War Tank (16,000) counts for more than 50% of an Infantry (1,500).
* **What it loses:** the damage it takes when the enemy fires first or fires back counts against the attack, at the price of its own unit. It no longer attacks when it would lose more than it destroys.
* **Finishing units off:** destroying a unit is worth 20% of its price on top of the damage, since it can't fire back.
* **Where it attacks from:** of the tiles beside the enemy, it picks the one where the counter-attack hurts least, such as a wood rather than plains.
* **Its headquarters:** an enemy standing on the AI's headquarters is attacked whatever it costs, as that unit could capture it.
* **The Cruise Missile** keeps its rule: it is only fired at targets worth at least half its price.
* **`Content/AI/Attack.json`** tunes this without recompiling: `destroyBonus` and `minimumGain`. [AI_SETTINGS.md](https://github.com/EricSnow/tbs/blob/master/AI_SETTINGS.md#attacks-attackjson) explains them.
* In code:
  * **`AttackDecision`** in `TBS.AI` scores plain-data `AttackOption`s and picks one, like `PurchaseDecision` does for buying. `AIUnitTurn.BestTarget` lists an option for each enemy and tile with `Unit.Forecast`. `PlayerAI.AttackScore` and the threshold of 10 damage are gone.
  * **`AttackSettingsReader`** reads `Attack.json`. What it shares with `PurchaseSettingsReader` (comments, unknown settings, numbers in a range) is now in `SettingsJson`. `DecisionFactory.CreateFromFiles` reads each decision's file on its own, so a mistake in one doesn't affect the other.

[Back to the update notes](Home#update-notes)
