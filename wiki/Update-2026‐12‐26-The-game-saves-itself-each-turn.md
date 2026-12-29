_Update 2026-12-26: The game saves itself each turn_

A game used to be saved only when you saved it from the pause menu, so a crash or a closed window lost everything since then. Now the game also saves itself (#179).
* **When:** at the start of each person's turn, once the computer players' units have stopped moving. You lose a day's play at most.
* **Where:** one saved game, `Autosave.json` in `%LOCALAPPDATA%\TBS\Saves`, replaced each time. It is deleted when the game is over.
* **Loading it:** it is in the Load game list like your own saves, usually first, shown by its map and day: "Autosave: Four Corners, day 12". The name "Autosave" is kept for it, so the Save game screen asks you for another one.
* **If it can't be written** (a full disk, for example), the game says so once and carries on; you can still save from the pause menu.
* In code:
  * **`Autosave`** (`TBS.Core.Saves`) decides when to save and when to delete, and is told by `GameplayScreen` when the board is still.
  * **`SaveStore.DisplayName`** gives the name the Load game screen shows.

[Back to the update notes](Home#update-notes)
