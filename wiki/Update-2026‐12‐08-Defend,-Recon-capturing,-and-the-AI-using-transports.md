_Update 2026-12-08: Defend, Recon capturing, and the AI using transports_

* **Defend replaces Wait** (#51). A unit that stays put can **Defend**, and a unit that moves can **Move and defend** (plain **Move** still just moves). Defending lasts until its player's next turn, and a gold shield shows in the unit's top-left corner. While defending:
  * Attacks on it do 10% less damage.
  * It fires first at an attacker it can reach, so the attacker hits back weakened, or not at all if it's destroyed. It doesn't fire a second time. Attackers out of its reach (Artillery, for example) get no first shot and no counter-attack.
  * A Cruise Missile attacking a defending unit is shot down before it hits.
  * The AI defends whenever a unit doesn't attack or capture.
* **The Recon can capture buildings** (#45), like Infantry, Mech and Bike. In the information box at the bottom left, a small flag after a unit's name shows that it can capture.
* **The AI uses transports** (#47):
  * A unit that can capture but has nothing to capture within two turns' walk (or only across water) boards a carrier it can reach.
  * Loaded carriers head for the nearest building to capture and drop their passengers within three tiles of it.
  * Empty carriers go to fetch waiting units.
  * When units are waiting and no carrier can take them, the AI buys the cheapest carrier for them that it can afford (often a Recon or Rig at a Factory).

[Back to the update notes](Home#update-notes)
