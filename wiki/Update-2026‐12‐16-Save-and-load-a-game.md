_Update 2026-12-16: Save and load a game_

You can save a game in progress and go on with it later (#95).
* **Save:** press Esc during your turn and choose **Save game**. The game suggests a name, such as `1W1 - Spann Island - day 5`, which you can change. It asks before replacing a saved game with the same name. You can't save while the computer is playing, so the entry isn't there then.
* **Load:** choose **Load game** in the main menu. The latest saved game is shown first; press Enter on it, or click it, to see the next one. You can also delete saved games there.
* **Everything is kept:** the map, the buildings and who owns them, each unit with its life, ammo, gas and cargo, the players' money, the day, and which units have already played.
* **A saved game is one file** in `%LOCALAPPDATA%\TBS\Saves`. It includes the map, so you can attach it to a bug report by itself, and it still loads if you edit the map later.
* Prices, ranges and damage aren't in the file: a loaded game uses those of the version of TBS you are playing.
* In code:
  * `Core/Saves/` has the format (`SavedGame`, described in `SAVE_FORMAT.md`), its JSON (`SavedGameJson`), the conversions from and to a `GameSession` (`SavedGameWriter`, `SavedGameLoader`) and the files (`SaveStore`). A file is checked before it is used, and the message says what is wrong with it.
  * Tests save and load a game every day on the bundled maps, and check that it goes exactly like the original.
  * `SaveGameScreen` and `LoadGameScreen` are the new screens. `GameplayScreen.ForMap` starts a new game and `GameplayScreen.ForSavedGame` goes on with a saved one.
  * `SafeFileWriter` replaces a file so that a failed save leaves the old one as it was. `MapStore` uses it too.

[Back to the update notes](Home#update-notes)
