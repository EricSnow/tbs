_Update 2026-12-24: Fuel rules, moving uses gas and planes can crash_

Every unit has always had gas, but nothing used it up. Now it matters (#151), and Airports, Rigs and carriers have a real job.
* **Moving uses gas:** as much as the move costs by the cheapest route, whichever route you draw. A unit can't move further than its gas allows. With none left it stays put until it is resupplied, but can still fight. Boarding a carrier and merging units use gas too.
* **Aircraft use gas every day,** at the start of their player's turn, from day 2: 5 for planes, 2 for copters. Units aboard a carrier use none.
* **A plane with no gas left crashes,** with anything aboard. Copters, ships and land units are only stranded.
* **Refuelling comes first:** an aircraft that starts its turn on one of your Airports or next to one of your Rigs is always saved, as is a stranded unit next to a Rig or aboard a carrier. A Seaplane can now also refuel on your Airports.
* **A player whose last unit crashes** is out of the game.
* **The unit details** show the gas left: "Move 6, gas 45/99".
* **The AI** flies aircraft that are low on gas back to an Airport before they can no longer make it. With none in reach, they keep fighting.
* **`1C3 - Air ace!`** has an Airport for each side, so planes there have somewhere to refuel.
* Saved games keep their format: gas was already saved, and older saves hold full tanks.
* In code:
  * **`Unit.MoveBudget`** (the lower of movement and gas) replaces `MovingDistance` wherever the question is how far a unit can go this turn: `GameSession`, `Unit.InExtandedRange` and the AI's moves.
  * **`Unit.Move(tile, gasUsed)`** takes the gas the move uses; `Unit.MoveTo` and `Unit.GasTo` work it out from `MovementRange`.
  * **`gasPerDay`** in `Units.json` (optional, 0 when left out). `GameSession.PassTurn` now uses daily gas, then heals and resupplies everyone, then removes crashed planes, so a Rig's place in the unit list no longer matters.
  * **The whole-game tests** check that units stay within their gas and that gas never goes below 0.

[Back to the update notes](Home#update-notes)
