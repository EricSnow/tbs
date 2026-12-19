_Update 2026-12-19: The AI leaves beaten headquarters alone_

* **The problem:** in a game with three or four players, AI units could head for the headquarters of a player who was already out, and wait next to it instead of fighting on.
* **Now:** they head for the headquarters of a player who is still in the game. One that was only just made neutral still counts, because taking it beats its player. AI units that can capture may still take a beaten player's headquarters, for its income.
* **In code:** `PlayerAI.PlayUnit`, one method of about 220 lines, is now the class `AIUnitTurn` (#133). Its `Play` method lists what an AI unit may do, the most important first, with one short method for each step. Apart from the change above, units play as before.

[Back to the update notes](Home#update-notes)