_Update 2026-12-17: A four-player map_

There is a new map to play: **1W2 - Four Corners** (#126). It is the first map that comes with the game for four players: you, in the bottom right corner, against three computer players. Everyone plays for themselves.
* **An island in the ocean,** 30 by 20 tiles, the largest a map can be.
* **The same start for everyone:** a headquarters, a city, a factory and no units. The four corners mirror each other.
* **Close by:** a neutral city one turn away for Infantry. Two turns away, there is an area with a factory, an airport and a city, and in the other direction a port on the coast.
* **In the middle:** eight neutral cities on an island of their own, with one bridge for each player.
* **Water to fight on:** a waterway crosses the island from north to south and goes round the middle, so ships can come close to the cities. They pass under the bridges.
* **Rivers:** soldiers on foot can wade through the four smaller rivers; vehicles need the bridges.
* In code:
  * The map is `UI/Content/Maps/1W2 - Four Corners.txt`. The waterway is made of sea, because ships can't enter river tiles.
  * `FourCornersMapTests` checks everything above, so a later change to the map can't break it unnoticed.

[Back to the update notes](Home#update-notes)
