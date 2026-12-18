_Update 2026-12-17: Unit colours that match the buildings_

Yellow, green and dark grey units now use the same shades as the buildings of their colour (#73).
* **Only the team colour changes.** Before, every colourful pixel was shifted, so green soldiers had green faces. Skin, cockpit glass, rotors, flames and metal now look the same for every player.
* **Red and blue units are unchanged,** as they are drawn in the art.
* **Where the art comes from** is now listed in [ASSETS.md](https://github.com/EricSnow/tbs/blob/master/ASSETS.md). The project's licence covers the code, not the art.
* In code:
  * `UnitColours.Recolour` looks each shade up in a table (a palette swap) instead of shifting its hue. Shades that aren't in the table are kept.
  * **New unit art** only needs red and blue, drawn with the reds in that table. A test names any other shade, to add to the table or to the list of shades that stay.
  * A sheet with its own yellow, green or dark grey is still used as it is.
  * The sprite sheet `advancewarsdaysofruinds.png`, which nothing used, is no longer built into the game. It is in `art/reference`.

[Back to the update notes](Home#update-notes)
