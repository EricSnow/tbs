_Update 2026-12-26: Play with friends on one computer_

Several people can now play on one computer, taking turns, against each other or together against the computer (#178).
* **The new Players screen:** **Start** now opens it before every game, in place of the **Teams** screen that only maps with more than two players had. Each player is a **Person** or the **Computer**: press Enter on a player or click them to switch. Player 1 starts as a person and the others as the computer, as before, so an ordinary game takes one more click.
* **Teams:** on maps with more than two players, the same screen still chooses each player's team, with the left and right arrow keys. With two players, the arrow keys switch between a person and the computer too.
* **At least one person:** a game with only the computer can't be started, because a game ends as soon as no person is left. There must still be at least two sides.
* **Taking turns:** the bar at the top now says whose turn it is, for example "Day 3, Player 2's turn". The computer plays only its own players, then hands over to the next person. When a person is knocked out, the others play on; the game ends in defeat only when no person is left.
* **With fog of war** (#186), the screen goes black between two people on different sides, until the next one presses a key or clicks, so neither sees what the other sees.
* **Saved games** already remembered who is a person, so a game between friends saves and loads as it is. The format doesn't change.
* In code:
  * `PlayerChoices` holds who plays each player and their `TeamChoices`, says why a game can't start, writes each line of the screen, and creates the `Player` or `PlayerAI` for `GameplayScreen.ForMap`.
  * `PlayersScreen` replaces `TeamsScreen`. `TurnLabel` writes the start of the top bar.
  * `HotSeatTests` play whole turns with two people, and save and load such a game.

[Back to the update notes](Home#update-notes)
