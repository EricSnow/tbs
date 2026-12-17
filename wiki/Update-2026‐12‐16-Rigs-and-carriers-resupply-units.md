_Update 2026-12-16: Rigs and carriers resupply units_

Units can get their ammo and gas back away from their own buildings (#109). It happens by itself at the start of their player's turn, and it is free.
* **Rig:** it refills its player's units on the four tiles next to it (not the diagonals), whatever their type, ships and aircraft included.
* **Every unit that carries others** (Recon, Rig, Lander, Submarine, Carrier, Gunboat and Transport Copter) refills the units aboard it.
* Neither heals: only buildings do. Buildings resupply as before (see [Units resupply on their own buildings](Update-2026%E2%80%9012%E2%80%9015-Units-resupply-on-their-own-buildings)).
* The AI's units resupply by the same rules, but the AI doesn't move its Rigs or units to make use of it.
* In code: `Unit.ResupplyOthers` holds the rule, and `GameSession` calls it at the start of a turn. Which units resupply the ones next to them is set by `resuppliesAdjacent` in `Units.json`, true only for the Rig.

[Back to the update notes](Home#update-notes)
