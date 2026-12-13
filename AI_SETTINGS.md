# AI settings

How the AI buys units can be tuned without recompiling, by editing a JSON file. This guide covers where the file is, what each setting does, how the AI uses them, and what happens when the file has a mistake.

## Where the file is

| | Path |
| --- | --- |
| In the installed or built game | `Content\AI\Purchase.json`, next to `TBS.UI.exe` (after a release build: `UI/bin/Release/net11.0-windows/Content/AI/Purchase.json`) |
| In the code | `UI/Content/AI/Purchase.json`. The build copies it next to the game. |

- **When it is read:** at the start of every game, when the map loads. Edit it, then start a new game; there's no need to restart TBS.
- **Who uses it:** every AI player in that game.
- **Editing the built copy:** a later build overwrites it whenever the copy in `UI/Content/AI` is newer. To keep a change, make it in `UI/Content/AI/Purchase.json`.
- **Missing file:** if the file is missing, the AI uses the built-in values.

## The file

The shipped file holds the built-in values, so the AI plays the same until you change something:

```jsonc
{
  "buyCaptureUnits": true,
  "buyMostExpensiveWhenAffordable": true,
  "getAheadWhenBehindBy": 2,
  "getAheadBy": 1,
  "shareMoney": true,
  "tieOrder": [ "Land", "Air", "Sea" ],
  "fallback": [ "Land", "Any" ]
}
```

- **Every setting is optional.** A missing one keeps its built-in value, so `{ "shareMoney": false }` is a complete file.
- **Comments are allowed** (`// ...` and `/* ... */`), and so are trailing commas.
- **Setting names are case-sensitive:** `getAheadBy`, not `GetAheadBy`. The kinds of unit (`Land`, `Sea`, `Air`, `Any`) aren't case-sensitive.
- **Back up** the shipped file before experimenting, or copy the values above to restore it.

## The settings

| Setting | Values | Built in | What it does |
| --- | --- | --- | --- |
| `buyCaptureUnits` | `true` or `false` | `true` | Buy a unit that can capture (Infantry, Mech, Bike or Recon) before anything else. It does so when it has none, or fewer than there are buildings that aren't its own, and it bought none this turn or on its previous turn. |
| `buyMostExpensiveWhenAffordable` | `true` or `false` | `true` | Whenever the AI can afford the most expensive unit its free buildings make, buy it. |
| `getAheadWhenBehindBy` | whole number, 1 to 99 | `2` | How far behind its strongest enemy in a grouping the AI must be, at the start of its turn, before it aims to get ahead instead of just drawing level. |
| `getAheadBy` | whole number, 0 to 99 | `1` | How many units ahead it then aims to be. `0` means it only ever draws level. |
| `shareMoney` | `true` or `false` | `true` | When it wants several units for one grouping, give each an equal share of the money. With `false`, it buys the best unit it can afford each time. |
| `tieOrder` | `Land`, `Sea` and `Air`, once each | `Land`, `Air`, `Sea` | Which grouping buys first when two want the same number of units. |
| `fallback` | a list of `Land`, `Sea`, `Air`, `Any` | `Land`, `Any` | What to buy, in order, when no free building makes the units an outnumbered grouping needs and no other grouping can buy anything. `Any` is any unit a free building makes. An empty list `[]` buys nothing. |

## How the AI buys units

A **grouping** is land, sea or air units. A **free building** is one of the AI's own factories, ports or airports with no unit on it. **The best unit** of a set is the most expensive one; at the same price, the one with the highest attack, then the toughest, then the fastest. That order isn't in the file.

At the end of its turn, after moving, the AI picks one purchase, makes it, then picks again, until it decides to buy nothing or has no free building left. Units it buys can't move until its next turn. Each pick goes through these steps, and the first that buys something wins:

1. **A unit that can capture** (if `buyCaptureUnits`): the best one it can afford, under the conditions in the table above.
2. **The most expensive unit** (if `buyMostExpensiveWhenAffordable`): if it has the money for the most expensive unit any free building makes, it buys that.
3. **Groupings.** For each of land, sea and air, it compares its own units with the most that any single enemy player has in that grouping, not all enemies added up.
   - Behind by `getAheadWhenBehindBy` or more at the start of its turn, it wants that enemy's count plus `getAheadBy`.
   - Behind by less, it wants to draw level. The target is set at the start of the turn, so it doesn't shrink as the AI buys.
   - The grouping that wants the most units goes first, then the next. Ties follow `tieOrder`.
   - Special cases: with no units at all and an enemy that can capture, land goes first. If nobody has any units, it buys one land unit.
4. **Buying for a grouping.**
   - A grouping that no free building makes is skipped, so its money isn't spent on something else by mistake.
   - Otherwise, with `shareMoney`, it divides its money by the number of units it still wants (at most the number of free buildings that make that grouping). It buys the best unit within that share, or the cheapest unit it can afford if none fits.
   - Without `shareMoney`, it buys the best unit it can afford.
   - If it can afford nothing for that grouping, it tries the next one.
5. **Fallback.** If a grouping was skipped because no free building makes it, and nothing else was bought, it tries each kind in `fallback` in order and buys the best one it can afford.
6. **Otherwise it saves its money.**

**Example with the built-in values:** the AI has 2 land units, its strongest enemy has 6, and it has 12,000 and two free factories.
1. Behind by 4 (2 or more), it aims for 6 + 1 = 7, so it wants 5 more.
2. Only two factories are free, so the money is split in two: 6,000 each.
3. The best land unit for 6,000 is Artillery, so it buys one at the first factory.
4. It picks again: 6,000 left, one factory, so a second Artillery.

## Recipes

Each of these is a complete file; anything not listed keeps its built-in value.

| To make the AI... | Use |
| --- | --- |
| Flood the map with cheaper units | `{ "getAheadWhenBehindBy": 1, "getAheadBy": 3 }` |
| Prefer a few strong units | `{ "shareMoney": false, "getAheadBy": 0 }` |
| Only ever draw level | `{ "getAheadBy": 0 }` |
| Build its navy first on a tie | `{ "tieOrder": [ "Sea", "Land", "Air" ] }` |
| Never buy units it didn't plan for | `{ "fallback": [] }` |
| Stop buying units just to capture | `{ "buyCaptureUnits": false }` |
| Not splurge when rich | `{ "buyMostExpensiveWhenAffordable": false }` |

With `buyMostExpensiveWhenAffordable` off, an AI that isn't outnumbered saves its money until it is.

## When the file has a mistake

If the file can't be read or has a wrong value, nothing in it is used: the AI uses the built-in values for that game. A message appears when the game starts, saying so and what is wrong. The game then plays on. The details are in English, and the same text goes to the debug output.

| Message (after `Purchase:`) | Fix |
| --- | --- |
| `This isn't valid JSON: …` | A missing quote, comma or brace; the rest of the message says where. |
| `The file must be an object, such as { "getAheadBy": 1 }.` | The file must start with `{` and end with `}`. |
| `The file has an unknown setting "…". Use …` | A misspelt or old name. Names are case-sensitive. |
| `"…" must be true or false, not ….` | Write `true` or `false` without quotes. |
| `"…" must be a whole number from 1 to 99, not ….` (0 to 99 for `getAheadBy`) | Write a number without quotes or decimals. |
| `"…" must be a list, such as [ "Land", "Any" ].` | Use square brackets, even for one item. |
| `"tieOrder", item 2: "Water" isn't a category. Use Land, Sea or Air.` | Fix the misspelt name. |
| `"fallback", item 1: "None" isn't a kind of unit. Use Land, Sea, Air or Any.` | Fix the misspelt name. To buy nothing, use `[]`. |
| `"tieOrder" must list Land, Sea and Air once each, in any order.` | List all three, once each. |
| `"fallback" lists a kind of unit twice.` | Remove the repeat. |
| A message about the file being locked or access denied | Close the editor that has the file open, or check its permissions. |

## For developers

The code lives in `TBS.AI` and `TBS.Core`.

| Part | Where |
| --- | --- |
| The settings and their built-in values | `AI/PurchaseSettings.cs` (`PurchaseSettings.BuiltIn`) |
| Reading and checking the JSON | `AI/PurchaseSettingsReader.cs` |
| The buying rules that use them | `AI/PurchaseDecision.cs`, `AI/PurchaseGrouping.cs` |
| Building decisions from the files, collecting problems | `DecisionFactory.CreateFromFiles` in `AI/DecisionFactory.cs` |
| Reading `Content/AI/<decision>.json` through `IFileSystem`; the message | `Core/Players/AIRulesFiles.cs` (`Load`, `ProblemsMessage`) |
| Showing the message | `UI/Screens/GameplayScreen.cs` |

To add a setting:
1. Add a property with its default to `PurchaseSettings`.
2. Read it in `PurchaseSettingsReader`: add its name to `Properties` and a line in `Parse`.
3. Use it in `PurchaseDecision` or `PurchaseGrouping`.
4. Add it to `UI/Content/AI/Purchase.json` with its built-in value, and to this guide.
5. Add tests:
   - the reader reads it and rejects bad values (`PurchaseSettingsReaderTests`);
   - it changes the decision as intended (`PurchaseSettingsTests`).

   The test that the shipped file holds the built-in values (`TheShippedFile_HoldsTheBuiltInSettings`) needs the new property added to its comparison.

Each decision has its own file, named after the decision (`PurchaseDecision.DecisionName` is `Purchase`). Only the purchase decision reads one so far; another decision would get its own reader in `DecisionFactory.CreateFromFiles`.
