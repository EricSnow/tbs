_Update 2026-12-10: AI turns shown step by step_

You can now watch the AI play its turn (#22). Before, its whole turn happened at once and the map just changed.
* **One unit at a time:** each AI unit slides to its new tile, then the game pauses briefly so you can see its attack or capture before the next unit moves. Units the AI buys appear together at the end of its turn.
* **Options → AI speed:** Instant, Fast or Normal (the default). Instant plays the AI's turn at once, as before. The choice is saved with your other settings.
  * Normal: 0.6 s slide and 0.3 s pause per unit. Fast: 0.25 s slide and 0.1 s pause.
* **Skipping:** press **Enter** or **left-click** during the AI's turn to finish the turns of every AI player at once, up to your next turn.
* While the AI plays, your clicks and keys don't control units, but the camera still scrolls and Escape still pauses (which also pauses the AI).
* **Your own moves** now slide visibly too. Before, a unit was deselected as soon as it moved, and only the selected unit was drawn sliding.
* The new text is in English and French.

In code:
* `PlayerAI.Think` is split into `StartTurn`, `PlayNextUnit` (plays one unit and returns an `AIStep`: the unit and the tile it started from) and `FinishTurn` (purchases). `Think` loops over them, so the AI decides exactly as before.
* `GameSession` has `IsAITurn`, `PlayAIStep()` (one unit, or the purchases and passing the turn; it stops as soon as the game ends) and `FinishAITurns()`. "End turn" from the menu only passes the turn, and the screen plays the AI. `EndTurn()` still plays every AI turn at once.
* `AISpeed` and `GeneralSettings.AISpeed`. The settings format is now version 2; older files get Normal.
* `TBS.UI.AITurnPlayback` paces the steps and holds the timings; it is unit-tested with a fake clock.
* `GameplayScreen` drives the playback and draws slides (with the life, cargo and shield marks) for every unit.

[Back to the update notes](Home#update-notes)
