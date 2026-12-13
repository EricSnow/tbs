_Update 2026-12-12: Rename a map in the editor_

* The map editor's menu (Esc) has a new **Rename map** entry. Type the new name and choose **Rename**; the status line shows the new name, with `*` until you save.
* A map's name is both its title and its file name, and they now stay the same: saving a renamed map saves it under the new name and removes the file with the old name. If saving fails, the old file is kept.
* A name another map already has is refused (names are compared ignoring case, as on Windows). Changing only the case of a map's name is allowed.
* Renaming a map that comes with the game saves your own copy under the new name; the original stays in the list. Renaming your own copy of such a map brings the original back under its old name.
* Map names can no longer start with `#`, in **New map** too: map files would skip that line as a comment, so the map couldn't be loaded.
* A map whose title differs from its file name (a file edited by hand) opens in the editor with the file name as its title, ready to save.
* The titles of three maps that come with the game now match their file names: **1C2 - Gunfighter!**, **1C3 - Air ace!** and **0 - Testmap**.
* In code: `MapDocument.Rename` (trims spaces, checks `GamePaths.IsValidMapName`, counts as an unsaved change) and `MapDocument.UseFileNameAsTitle`. `MapStore.Save` takes the previous name: it writes the new file first, then deletes the user's file under the old name, and returns false when that file couldn't be deleted. `MapStore.IsTakenByAnotherMap` checks a new name. `GamePaths.IsValidMapName` now also refuses a leading `#`. The rename screen is `MapRenameScreen`. A test checks that every bundled map's title matches its file name.

[Back to the update notes](Home#update-notes)
