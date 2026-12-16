_Update 2026-12-15: Units resupply on their own buildings_

Units no longer lose their main weapon for the rest of the game once it runs out (#84).
* At the start of a player's turn, units on a building that can heal them now also get all their ammo and gas back. It is free, and works for undamaged units too.
* The rule is the same as for healing: the building must belong to the player and be of the type that builds the unit, so ships resupply in ports and planes and copters at airports. Units from a factory can use any of the player's buildings.
* Merged units that hold more than the starting ammo keep it.
* The information box shows the refilled ammo, for example `Tank gun (6)`.
* Gas is refilled too, but nothing uses it up yet.
* The AI's units resupply by the same rule, but the AI doesn't go to a building just for ammo.
* In code: `Unit.IsServicedBy` holds the rule for healing and resupplying, and `Unit.Resupply` does the refill. `GameSession` calls both at the start of a turn.

[Back to the update notes](Home#update-notes)
