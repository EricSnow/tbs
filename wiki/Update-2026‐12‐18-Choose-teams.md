_Update 2026-12-18: Choose teams_

In games with more than two players, you can now play in teams (#127). Without teams, everyone still plays for themselves, as before.
* **Choosing teams:** on a map with more than two players, such as **1W2 - Four Corners**, **Start** opens the new **Teams** screen. Put each player, you included, with the Eagles, the Cobras, the Wolves or the Bears, or leave them on no team: press Enter on a player, click them, or use the left and right arrow keys. There must be at least two sides.
* **Allies don't fight each other:** they can't attack each other or capture each other's buildings. Their units can move through each other, but not stop on the same tile.
* **The rest stays separate:** each player has their own money, buildings and carriers.
* **Winning:** a team wins together once no enemy is left. If you are knocked out, the game ends in defeat, even with an ally still fighting.
* **Computer players** leave their allies alone, and fight everyone else.
* **During the game,** the bar at the top names each player's team next to their money.
* **Saved games** remember the teams. Games saved before this update still load, with no teams. Older versions of TBS can't load games saved from now on.
* In code:
  * `Team` and `Player.IsFriendOf` say who is an enemy, and `Building.CanBeCapturedBy` what a player may capture. Attacks, movement, the end of the game and the computer players all use them.
  * `TeamsScreen` is the new screen, and `TeamChoices` its logic. `MoneyLabel` writes the text of the top bar.
  * The saved-game format is now version 2 (see `SAVE_FORMAT.md`).

[Back to the update notes](Home#update-notes)
