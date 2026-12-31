_Update 2026-12-31: Day limit_

A game can now have a set length (#234), the first of the match rules of #209. Choose "Day limit" before starting, and the game ends after that many days, whoever is ahead winning, so a short game no longer depends on taking a headquarters.
* **Choosing it:** the game selection menu has a "Day limit" entry, after "Fog of war". Enter, Left or Right steps through None, 10, 15, 20 and 30 days. None, the default, plays as before.
* **The end:** when the last player still in the game ends their turn on the limit day, the game is over. The side with the most buildings (every kind counts, headquarters included) wins; a team's buildings add up. A tie between the leading sides is a draw. The message says so, for example "Day limit reached: Player 2 wins, with the most buildings (14)."
* **The usual ways to win still work:** taking a headquarters or wiping out the enemy before the limit ends the game as always.
* **Shown:** the top bar says "Day 7/15, Player 2's turn" in a game with a limit.
* **Saved games** keep the limit, and the autosave too.
* **The AI** doesn't play towards the limit: it plays the same way, with or without one.
* In code:
  * **`MatchRules`** (`Core/Session`) holds the limits chosen before a game: `DayLimit` now, and `CaptureLimit` for #235, which is saved already but has no rule yet. `GameSession.Rules` is `MatchRules.None` unless set.
  * **`GameSession.PassTurn`** ends the game at the limit before the day goes up, so the game ends on the limit day; defeated players are skipped when working out who plays last.
  * **`MatchRuleChoices`** (`UI`) is the menu's choice, given to `FogOption.StartOn`; `TurnLabel` shows the limit.
  * **Saved games** are now version 5, with optional `dayLimit` and `captureLimit` (see `SAVE_FORMAT.md`); older files load with no limits.

[Back to the update notes](Home#update-notes)
