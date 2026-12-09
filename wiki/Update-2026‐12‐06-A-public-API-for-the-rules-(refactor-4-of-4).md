_Update 2026-12-06: A public API for the rules (refactor 4 of 4)_

Last part of the project reorganisation (#34, #38). Nothing changes for players.
* **`TBS.Core` has a public API.** Types and members are `public` only when `TBS.UI` uses them (or a public signature exposes them); everything else is `internal`. `TBS.UI` no longer sees `TBS.Core`'s internals.
  * Test-only seams, such as the constructors taking `IFileSystem`, are `internal`; the tests still see them through `InternalsVisibleTo`.
  * The generated `Strings` class is public, since the UI shows these strings too.
* **`TBS.AI`** works the same way, judged by what the game uses. `PurchasePriority`, the response factories and the request helpers are now `internal`.
* **`TBS.UI`**, the executable, has only `internal` types.
* **`private protected`** replaces `protected` where only same-project subclasses need a member (`SettingsBase.UpgradeFrom`, `DecisionResponse`'s constructor, `Player`'s setters). `DecisionHandler` keeps `protected`: `PurchaseHandler` derives from it in `TBS.Core`.
* **XML docs:** `TBS.Core` and `TBS.AI` generate a documentation file, and the build warns about undocumented public members (CS1591). Every public type and member is documented, and the build has no warnings.
* `Node` (path search) has its own file.

[Back to the update notes](Home#update-notes)
