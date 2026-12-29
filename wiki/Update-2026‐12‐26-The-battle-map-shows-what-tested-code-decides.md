_Update 2026-12-26: The battle map shows what tested code decides_

* Nothing should look different in a game: the move and attack markers, the numbered path to the cursor, and greyed and mirrored units are drawn as before.
* One small change you can't see: where the selected unit's moves and the hovered unit's moves overlap, a tile is drawn with one move marker instead of two on top of each other. The battle map is also walked once per frame for markers instead of three times.
* In code: `TBS.UI.BoardMarkers` decides what `GameplayScreen.Draw` shows, so it is covered by tests (`BoardMarkersTests`) instead of living in the untested screen:
  * `MarkersAt(x, y)` returns `TileMarkers` flags (`Move`, `Attack`) merging the selected unit's moves and the enemies it can hurt, the right-click range (`BoardInteraction`) and the hovered unit's ranges (`HoverRanges`).
  * `PathLabels()` lists the steps of `GameSession.MovePath` to number, each a `PathLabel` with its tile, distance and `PathLabelKind` (`Free`, `Friend`, `Enemy`); the screen picks the colour. A path onto an enemy is shown only for units that attack after moving.
  * `IsGreyed(unit)` and `IsMirrored(unit)` decide each unit's tint and flip, for both the big and the small sprite.

[Back to the update notes](Home#update-notes)
