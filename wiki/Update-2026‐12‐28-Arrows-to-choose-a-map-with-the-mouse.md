_Update 2026-12-28: Arrows to choose a map with the mouse_

The map on the **Play** screen now has an arrow on each side, to show that you can go through the maps (#223). The lists on **Edit map** and **Load game** have them too.
* **Click an arrow** for the previous or next one. The Left and Right keys do the same while the list is selected, as it is when the screen opens.
* **The arrow turns to its negative colours** for a moment, whether you click it or press its key. Enter and a click on the name go to the next one, as before, and show it on the right arrow.
* **The arrows stay where they are** while the names change, so you can keep clicking. A list with one name, or none, has no arrows.
* **Skins** can replace the picture, `Menu/Arrow` (see `SKINS.md`).
* In code:
  * **`MenuEntry.Choices`** holds every text an entry can show. `MenuScreen` draws the arrows of an entry with more than one, and handles the clicks, so another menu gets them by setting it.
  * **`EntryArrows`**, **`MenuTarget`** and **`ArrowFlash`** say where the arrows are, what the mouse points at, and which arrow shows as pressed. They have tests.

[Back to the update notes](Home#update-notes)
