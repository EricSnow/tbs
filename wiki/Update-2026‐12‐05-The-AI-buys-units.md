_Update 2026-12-05: The AI buys units_

* AI players now buy units with their factories, ports and airports (#23). Before, they never did, even with plenty of money. After moving its units each turn, the AI decides what to buy at each free production building, while its money lasts:
  * If it can afford the most expensive unit its free buildings make, it buys the most expensive unit there.
  * If it has no units: land units when an enemy can capture its headquarters or has land units. Otherwise air, then sea, to match the enemies; otherwise land.
  * If it has units: whichever of land, air or sea the enemies (all together) have more of. When it isn't outnumbered, it saves its money.
  * It buys the most expensive affordable unit of that kind the building makes. If the building can't make that kind, it tries land, then any unit.
  * Between units of the same price, it prefers the one with the highest attack, then the one that can take the most hits, then the one that moves furthest.
    * Attack is the average damage the unit's best weapon does to every unit type. Hits are 100 ÷ the average damage it takes from the units that can hurt it. Both come from the damage chart.
    * With today's data: Mech over Bike, Flare over Rig, Anti-Air over Tank, Medium Tank over Missiles, Bomber over Fighter.
  * New units wait until the next turn, like the player's.
* The rules live in a new **`TBS.AI`** library (`AI/`), which has no game or MonoGame types:
  * Decisions implement `IDecision<TRequest, TResponse>` and are created by name through `DecisionFactory`.
  * The game carries their responses out with a `DecisionHandler<TResponse>`: `PurchaseHandler`, used by `AIPurchasing`.
  * The CI coverage gate includes `TBS.AI`.
  * Loading the rules from a JSON file is planned in #31.

[Back to the update notes](Home#update-notes)
