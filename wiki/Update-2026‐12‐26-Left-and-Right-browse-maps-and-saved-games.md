_Update 2026-12-26: Left and Right browse maps and saved games_

On the **Play**, **Edit map** and **Load game** screens, Left and Right now step through the maps or saved games, back and forth, as they already change values on Options and on the map's players (#169). Enter still steps forward.
* Deleting a saved game or a map still shows the one that followed it, or the first one after deleting the last. Deleting your copy of a bundled map still leaves the bundled map in the list.
* In code: **`ListChoice`** (in `TBS.UI`) is the one tested list the three screens browse: the name shown, stepping with wrapping at both ends, and removing the name shown. The screens no longer keep their own index.

[Back to the update notes](Home#update-notes)
