_Update 2026-12-10: Maps saved per user_

* Maps you create or edit in the map editor are now saved in `%LOCALAPPDATA%\TBS\Maps`, next to your settings. They survive rebuilding or reinstalling the game, and saving works when the game folder isn't writable (for example under Program Files).
* The maps that come with the game are never changed. Editing one and saving it keeps your version in your own maps folder; from then on, your version is the one the battle map list and the editor use.
* The map lists show the maps from both places, each name once.
* Only your own maps can be deleted. Choosing **Delete** on a map that comes with the game says it can't be deleted. Deleting your version of such a map asks first, then brings the original back.
* Maps saved in the game folder by older versions still appear, as maps that come with the game; saving one keeps a copy in your maps folder.
* In code: `MapStore` reads two folders, `GamePaths.MapsDirectory` (bundled, read-only) and `GamePaths.UserMapsDirectory`. A user map hides a bundled map of the same name (names compared ignoring case). `Create` and `Save` always write to the user folder, `Delete` refuses anything but a user map, and `IsUserMap` / `IsBundledMap` tell the editor which is which. It still goes through `IFileSystem`, so the rules are unit-tested.

[Back to the update notes](Home#update-notes)
