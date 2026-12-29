_Update 2026-12-24: Tab selects the next unit that can still act_

On a big map it was easy to lose track of the units you hadn't moved yet, and to end your turn with some still waiting (#152).
* **Tab** selects the next of your units that can still act, as if you had clicked it, and the view moves to show it. **Shift+Tab** goes to the previous one. Units go round in a fixed order, so pressing Tab again and again visits each of them once. Units aboard a transport are skipped. Tab does nothing during the computer's turn or with a menu open.
* **"End turn"** says how many of your units haven't moved yet, for example "End turn (3 units ready)". It stays "End turn" when they all have. Choosing "Defend" counts as having moved.
* In code:
  * **`GameSession.ReadyUnits`** lists the current player's units that haven't moved.
  * **`BoardInteraction.SelectNextUnit`** picks and selects the next or previous one; **`BoardView.CentreOn`** centres the view on it.
  * **`ContextMenuLabels.For`** takes the number of ready units, with new texts in English, French and Spanish.

[Back to the update notes](Home#update-notes)
