_Update 2026-12-02: The map fills the window_

* The battle map and the map editor scale up to fill the window, keep their proportions and stay centred. The map is rendered at the next whole-number scale with sharp pixels and then resized, so the pixel art stays crisp at any size (`BoardView`, `Screens/BoardRenderer.cs`).
* Maps are never shrunk below their normal size: a map that doesn't fit scrolls with the arrow keys, and the camera stops at the map's edges.
* The battle HUD is in bars along the top (day and each player's money, wrapping onto more rows in a narrow window) and the bottom (tile information, frame rate, debug information), so it never covers the map (`HudLayout`). The context menu stays at normal size next to the tile it was opened on, and is kept inside the window.
* The window can be resized by dragging its edges; the map re-fits straight away, and the size is remembered for the next run.

[Back to the update notes](Home#update-notes)
