_Update 2026-12-10: AI purchase rules in a file_

* What the AI buys (#23) can now be changed without recompiling (#31). The rules live in **`Content/AI/Purchase.json`** in the game's folder; the README's "AI rules" section describes the format.
  * The shipped file holds the same rules as before, so the AI plays exactly as it did.
  * Each rule says what kind of unit to buy (`Any`, `Land`, `Sea`, `Air` or `None`) when its conditions hold: whether the AI can afford its most expensive unit, has no units, faces an enemy that can capture, faces enemies of a kind, or is outnumbered in a kind. The first rule that applies wins; the last one always applies.
  * A `fallback` list says what to try when the building can't make that kind.
  * If the file is missing, the game uses the built-in rules. If it is invalid, it uses them too and reports what is wrong and where (for now in the debug output).
* In the code:
  * `TBS.AI`: `PurchaseDecision` follows `PurchaseRules` (a list of `PurchaseRule`s, each a `PurchaseCondition`, a priority and a reason, plus the fallback). `PurchaseRules.BuiltIn` holds the built-in rules, and `PurchaseRulesReader` reads the JSON, with a clear message for each mistake.
  * `DecisionFactory.CreateFromFiles` asks for each decision's rules file by name and lists any it couldn't use in `Problems`.
  * `TBS.Core`: `AIRulesFiles` reads `Content/AI/<decision>.json` through `IFileSystem`; the gameplay screen gives every AI player the loaded decisions.
  * A test checks that the shipped file holds exactly the built-in rules.

[Back to the update notes](Home#update-notes)
