_Update 2026-12-09: New capture rules_

Capturing is faster, and works in two steps against an enemy (#77).
* **Neutral (grey) buildings** become yours as soon as a unit captures them. There is no more waiting a turn.
* **Enemy buildings** turn **neutral** when captured. Capture them again, on the next turn or later, to make them yours. A neutral building gives nobody income or units, so turning an enemy building grey and moving on is a way to disrupt them.
* **Headquarters:**
  * Capturing an enemy HQ turns it neutral, but its owner isn't defeated yet and can win it back by capturing it.
  * If an enemy captures it while it's neutral, its owner is defeated.
* **The capture marker** now shows a building an enemy has just made neutral. It stays until that enemy's next turn, so everyone can see what happened.
* A unit's life no longer matters when capturing, and units don't "keep capturing" over several turns.
* **The AI** captures neutral buildings at once, and takes enemy buildings over two turns.
* In code:
  * `Building.Capture` now does the neutralizing and the taking.
  * `Building.HomePlayer` remembers whose headquarters it is.
  * `Building.Neutralized` drives the marker.
  * Capture progress (`CaptureStatus`, `StopCapture`, `Unit.Capturing`) is gone.

[Back to the update notes](Home#update-notes)
