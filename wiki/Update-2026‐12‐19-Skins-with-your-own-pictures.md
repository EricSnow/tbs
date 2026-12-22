_Update 2026-12-19: Skins with your own pictures_

You can now draw the game your own way (#139). A **skin** is a folder of pictures that replace the game's: the terrain, the units, the buildings, the background and the rest. The game's own pictures never change, so you can always go back.
* **Choosing a skin:** **Skin** in Options goes through **Default** (the game's own art) and each of your skins. It applies to whatever you open after leaving Options, such as a game or the map editor.
* **Making one:** **New skin from default** in Options makes a skin with a copy of every picture, and **Open skins folder** shows where it is. Change the pictures you want, and delete the rest: the game uses its own for anything a skin leaves out.
* **Files that don't fit:** a picture must be the same size and type as the original. If it isn't, the game uses its own and tells you which file is wrong.
* **Player colours:** draw your units in red and blue, and the game makes the other three colours from the red ones, or draw all five yourself.
* **Sharing:** zip a skin's folder, and unzip someone else's into yours.
* [`SKINS.md`](https://github.com/EricSnow/tbs/blob/master/SKINS.md) lists every picture with its size and layout, and the reds that become a player's colour.
* Options has three more entries, so it draws them smaller when the window is too low for all of them.
* In code:
  * Pictures no longer go through the content pipeline, which now only builds the fonts. The PNG and JPEG files ship with the game, `art.json` lists them with their sheet layouts (read by `ArtManifest`), and `ArtLibrary` loads them when a screen opens.
  * `SkinStore` finds and makes skins, `SkinResolver` checks their files, and `ActiveSkin` is the one in use.
  * The settings file is now version 3: it remembers the skin. Older files get the game's own art.

[Back to the update notes](Home#update-notes)
