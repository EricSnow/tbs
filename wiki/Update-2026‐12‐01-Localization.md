_Update 2026-12-01: Localization_

* All text shown to the player now comes from .NET resource files in `Windows/Localization`: menus, messages, the in-game HUD and context menu, game over messages, map loading errors, and the names of units, terrains and buildings. The currency symbol is still part of the code.
* English is the neutral language (`Strings.resx`). A French translation (`Strings.fr.resx`) is included; it was machine-assisted and should be reviewed by a native speaker.
* Options → Language switches between the Windows display language (the default), English and French. The choice is saved in the settings.

## Adding a language
1. Copy `Core/Localization/Strings.fr.resx` to `Strings.<culture>.resx` (for example `Strings.de.resx`) and translate the values. Keep `{0}`, `{1}` placeholders and `\n` line breaks. The comments in `Strings.resx` explain each placeholder.
2. Add the language to `Languages.Available` in `Core/Localization/Languages.cs`, with its name written in that language.
3. The fonts in `UI/Content/Fonts` contain Latin-1 characters (plus €, Œ/œ and typographic quotes). For other scripts, add the needed character ranges to the `.spritefont` files and make sure the font has those glyphs.

Unit, terrain and building names use the keys `Unit_`, `Terrain_` and `Building_` followed by the ID from `Units.xml` or the map files, with spaces and hyphens removed (for example `Unit_BattleCopter`). The build generates the `TBS.Localization.Strings` class from `Strings.resx`; there is no designer file to update.

[Back to the update notes](Home#update-notes)
