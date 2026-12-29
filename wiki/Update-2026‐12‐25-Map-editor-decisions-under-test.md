_Update 2026-12-25: Map editor decisions under test_

Nothing changes for players: the map editor's palette, its owner and life buttons and saving work as before (#167). The decisions behind them moved out of `MapEditorScreen`, which screens' coverage doesn't count, into classes with tests.
* **`EditorTools.OwnerFor`** (in `Core/Editor`) is the one rule for the owner a click gives: the chosen owner, at most the last player, and never neutral for units. Placing, the owner button and the palette's icons all use it, so they can't disagree.
* **`EditorTools.StepLife`** wraps the life of placed units from 10 to 1 and back, as the life button did.
* **`EditorItems`** (in `UI`) maps each palette cell to the terrain, building or unit it stands for, and back. Units are sorted by name, ordinally, so the order is the same in every language.
* **`EditorSaving`** (in `UI`) turns the map's problems into what saving does: errors stop the save, warnings ask first, and otherwise the map is saved.

[Back to the update notes](Home#update-notes)
