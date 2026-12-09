_Update 2026-12-02: Settings saved per user_

* Settings are now saved per user in `%LOCALAPPDATA%\TBS\settings.xml`, so they survive rebuilding or reinstalling the game and work when the game folder isn't writable. On first run, settings from older versions (`Content\Settings\GeneralSettings.xml` in the game folder) are copied over.
* Settings are written to a temporary file that then replaces the old one, so a failed save never leaves a half-written file. If saving fails, the game says why. A settings file that can't be read is kept as `settings.xml.corrupt` and the defaults are used.
* The file records a format version (`Version`). When the format changes, raise `GeneralSettings.CurrentVersion` and convert older files in `UpgradeFrom` (see `Settings/SettingsBase.cs`).
* The window reopens at the size and position it had when the game was closed. If that position is no longer on a monitor (for example after a second monitor was unplugged), the window is moved onto the main display.
* **Options → Reset to defaults** (with a confirmation) puts every option back to its default, including the language and window size.

[Back to the update notes](Home#update-notes)
