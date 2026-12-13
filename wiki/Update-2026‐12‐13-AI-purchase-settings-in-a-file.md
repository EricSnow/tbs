_Update 2026-12-13: AI purchase settings in a file_

* How the AI buys units can be tuned without recompiling, in `Content/AI/Purchase.json` in the game's folder: whether it buys a unit that can capture first, whether it buys the most expensive unit when it can afford it, how far behind it must be before it aims to get ahead and by how much, whether it shares its money between units, which grouping buys first on a tie, and what it buys when no free building makes what it needs. [`AI_SETTINGS.md`](https://github.com/EricSnow/tbs/blob/master/AI_SETTINGS.md) in the repository explains each setting, with example files.
* The shipped file holds the values built into the game, so nothing changes until you edit it. Every setting is optional; a missing file means the built-in values.
* A file that can't be read or has a wrong value is reported in a message when a game starts, saying what is wrong and where; the AI then uses the built-in values.
* In code: `PurchaseSettings` holds the values (`BuiltIn` for the defaults), and `PurchaseDecision` and `PurchaseGrouping` take them. `PurchaseSettingsReader` reads and checks the JSON. `DecisionFactory.CreateFromFiles` builds the decisions from the files and lists what went wrong in `Problems`. `AIRulesFiles` reads `Content/AI/<decision>.json` through `IFileSystem`, and `ProblemsMessage` builds the message `GameplayScreen` shows (`Strings.Error_AISettings`).

[Back to the update notes](Home#update-notes)
