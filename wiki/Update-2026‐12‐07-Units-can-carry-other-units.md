_Update 2026-12-07: Units can carry other units_

Some units can now carry others (#41).
* **Boarding:** move a unit onto a friendly carrier that takes its type and choose **Board**. The unit leaves the map, and it moves (and is lost) with its carrier.
  * A message explains when it can't board: the carrier has no room left, or the unit carries units itself (only empty units can be carried).
* **Dropping:** a carrier with units aboard has a **Drop** entry where it ends its move. The units land on free tiles they can stand on, up to two tiles away (diagonals count as one), nearest first.
  * Units that don't fit stay aboard, and a message says how many.
  * Dropping ends the carrier's turn, and dropped units can't act until the next turn.
* **A gold number** at the bottom left of a carrier shows how many units it carries.
* **Who carries what** (room / what it takes):
  * Recon: 1 / Infantry, Mech.
  * Rig: 4 / Infantry, Mech.
  * Transport Copter: 4 / land units up to Medium Tank, plus Artillery and Anti-Tank (no War Tank, Rocket Truck, Missile Truck or Rig).
  * Gunboat: 2 / Infantry, Mech.
  * Carrier: 8 / aircraft and helicopters.
  * Lander: 4 / the same land units as the Transport Copter, plus the War Tank.
  * Sizes: Infantry, Mech, Bike and Flare take 1; Recon, Anti-Air, Tank, Anti-Tank and most aircraft take 2; Medium Tank, Artillery and Battle Copter take 3; War Tank and Transport Copter take 4; Bomber takes 6.
* **The Rig** now has a machine gun, as strong as Infantry's.
* **Renamed:** Rockets is now the **Rocket Truck**, and Missiles the **Missile Truck** (in French, *Camion lance-roquettes* and *Camion lance-missiles*). Maps that place them use the new names.
* **Units.xml** has three new optional attributes: `CarrySize` (default 1), `CarryCapacity` (default 0) and `CanCarry` (unit names, comma-separated). The file is checked when the game starts, with a clear error for a missing or invalid value.
* In code, each unit type's data is now a `UnitDefinition`, read once from Units.xml, and a unit is created from it.
* The AI doesn't use transports yet.

[Back to the update notes](Home#update-notes)
