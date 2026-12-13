_Update 2026-12-13: The AI captures more buildings_

* The AI now builds up its income: when it has no units that can capture buildings (Infantry, Mech, Bike, Recon), or fewer than there are buildings that aren't its own (neutral ones and other players', headquarters included), it buys one first, before its other purchases. It buys at most one every other turn: not when it bought one this turn or on its previous turn. It picks the most expensive one it can afford, so a Recon when it has 4,000; a Mech rather than a Bike at the same price. At a port or airport, or without the money, it buys as before.
* A carrier the AI buys to give its units a lift counts too, since a Recon can capture.
* With nothing to capture in reach, the AI's units that can capture walk towards the nearest building to capture (the shortest walk) rather than the enemy headquarters, each to a different building. Units that can't walk to any building still head for the headquarters.
* On the way, they no longer attack whatever is in reach: they attack only when the tile they would move to could be attacked by an enemy next turn. A Mech still attacks a vehicle it can reach. Capturing a building in reach still comes first, and other units fight as before.
* The AI doesn't defend its headquarters yet; that is for a separate change.
* In code: `PurchaseDecision` has a new first rule (`WhyBuyACaptureUnit`, priority `PurchasePriority.Capture`); `PurchaseRequest` carries the AI's capture-units (those aboard carriers included), the buildings to capture and whether it bought one recently; `UnitOption.CanCapture`. `PlayerAI` remembers recent purchases (`RecordPurchase`, `BoughtCaptureUnitRecently`, moved on by `StartTurn`). The new `AICapture` plans the walk to a building (`PlanTowardsABuilding`, `Follow`), keeps one unit per building a turn, and decides when to fight instead (`Threatened`, `Targets`).

[Back to the update notes](Home#update-notes)
