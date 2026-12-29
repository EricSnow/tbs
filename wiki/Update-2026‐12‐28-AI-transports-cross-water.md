_Update 2026-12-28: AI transports cross water_

The computer's transports didn't look at the water in their way (#165). It bought Recons for units that could only leave their island by ship, loaded ones dropped their passengers back on their own shore and picked them up again, and ships waited at sea where nobody could board.
* **It buys the right carrier:** the cheapest one that can really take a waiting unit to something to capture, even if a cheaper one could carry it but not get there. Across a strait that is a Gunboat, a Lander or a Transport Copter, not a Recon.
* **Units go to meet it:** a unit that can't walk to anything to capture goes to the beach or port nearest it, and the carrier picks it up there. A unit that stands on the only such tile steps aside first.
* **Carriers go round land:** a loaded carrier takes the shortest way it can really go, and drops its passengers where they can walk to a building within two turns.
* **No more waiting for nothing:** when no carrier can help a unit, the computer doesn't buy one for it or board it, and the unit gets on with fighting or defending. A loaded carrier with nowhere to go lets its passengers off.
* The rules are the same for players: units still board and get off as before. On the bundled maps, where every building can be reached on foot, there is little to see.
* In code:
  * `AILift` (`TBS.Core.Players`) says where one unit can board a carrier and be dropped, by terrain alone. `AITransport` uses it to buy, board, fetch and deliver, and `AIUnitTurn` has a new step, `MeetCarrier`.
  * `TerrainReach` (`TBS.Core.Pathfinding`) works out move costs over the whole map for a unit type.
  * `Unit.TilesInDropReach` gives the tiles of a drop in the order `PlanDrop` uses them.

[Back to the update notes](Home#update-notes)
