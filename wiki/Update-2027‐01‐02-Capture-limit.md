_Update 2027-01-02: Capture limit_

A game can now be won by holding enough buildings (#235), the second of the match rules of #209 after the day limit. Choose "Capture limit" before starting, and the first side to own that many buildings wins at once.
* **Choosing it:** the game selection menu has a "Capture limit" entry, after "Day limit". Enter, Left or Right steps through None, 10, 15, 20 and 25 buildings. None, the default, plays as before. A map only offers the limits it has enough buildings for (every kind counts, neutral ones and headquarters included), so a map with 12 buildings offers None and 10. A limit the next map doesn't allow becomes the highest one it does.
* **The end:** as soon as a side owns at least that many buildings, it wins, during its turn, right after the capture. A team's buildings add up. A building you have only neutralized (an enemy's, taken once) counts for no one until you capture it again. The message says so, for example "Capture limit reached: Player 2 wins, with 15 buildings."
* **The usual ways to win still work,** and the day limit too: whichever comes first ends the game.
* **Saved games** keep the limit, and the autosave too. The saved-game format doesn't change: version 5 already had `captureLimit`.
* **The AI** doesn't play towards the limit: it plays the same way, with or without one.
* In code:
  * **`GameSession.CheckForGameOver`** decides it, after the usual checks, so the last side left still gets the usual message. `Sides()` (each side still in the game and its buildings) is shared with the day limit.
  * **`MatchRuleChoices`** (`UI`) steps through the limits, and `ForMap` leaves out those above the chosen map's building count; `GameSelectScreen` reads the map's buildings when the map changes.
  * **Texts:** `Play_CaptureLimit`, `Play_CaptureLimitNone`, `GameOver_CaptureLimitWin` and `GameOver_CaptureLimitTeamWin`, in English, French and Spanish.

[Back to the update notes](Home#update-notes)
