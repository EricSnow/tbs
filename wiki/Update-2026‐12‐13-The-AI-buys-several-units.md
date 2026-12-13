_Update 2026-12-13: The AI buys several units_

* The AI now compares itself with its **strongest** enemy in each grouping (land, sea, air) instead of all its enemies added up, which matters on maps with three or four players.
* Outnumbered by two or more in a grouping, it aims to outnumber that enemy by one, and shares its money between as many units as its free buildings can make that turn. For example, with 2 land units against 6, 12,000 and two free factories, it now buys two Artillery instead of one Medium Tank. Each unit costs at most an equal share of the money; when no unit fits a share, it buys the cheapest it can afford.
* Outnumbered by one, it still buys the best unit it can afford to draw level.
* The most outnumbered grouping buys first; ties go land, air, sea. A grouping is served at the buildings that make it: outnumbered only at sea, the AI no longer spends its money on a land unit just because a factory comes before its port on the map.
* It falls back to a land unit (or any unit) only when no free building makes what it needs and no other outnumbered grouping can buy anything.
* Unchanged: one unit that can capture first when it needs one; the most expensive unit when it can afford it; a land unit first when it has no units and an enemy can capture its headquarters.
* In code: `PurchaseDecision` now chooses the next purchase for the whole turn, and `AIPurchasing.BuyUnits` asks again after each purchase until it says to buy nothing. `PurchaseRequest` takes every free building (one entry each), each enemy player's counts (`Enemies` is the strongest in each grouping, `UnitCounts.MostOfEach`) and the units bought this turn. The new `PurchaseGrouping` holds one grouping's rules (`Wanted`, `WhyBuy`, `CanBeMade`, `Choose`), `PurchasePlanStep` one line of the plan, and `UnitRanking` the order in which units are chosen.

[Back to the update notes](Home#update-notes)
