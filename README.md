# TBS

## About
T.B.S. - Tiny Battle Simulacrum

A fan made Advance Wars style turn based strategy game using MonoGame and C#.

## Authors
* Nicolas Faure (original)
* Eric Snow (forked update)

## License
The game is licensed under the [Apache License 2.0](http://www.apache.org/licenses/LICENSE-2.0).

## Contributing
Contributions are welcome, from people and from AI tools and agents alike. Please follow the [code of conduct](CODE_OF_CONDUCT.md). Agents (and people) can find how work is planned, tested and reviewed in [`CLAUDE.md`](CLAUDE.md).

## Building and running
Needs Windows and the .NET 11 SDK.
```
dotnet tool restore
dotnet build TBS.sln --configuration Release
dotnet run --project UI/TBS.UI.csproj
```

### Running the tests
```
dotnet test --project Tests/TBS.Tests.csproj
```
Visual Studio's Test Explorer runs them too. Test data comes from the game itself: `Units.xml`, the maps in `UI/Content/Maps` and the `.resx` files are copied next to the tests.

### Code coverage
* CI measures line coverage of the **game logic**: the `TBS.Core`, `TBS.UI` and `TBS.AI` assemblies, without the UI's screens and screen management (`TBS.UI.Screens`, `TBS.UI.ScreenManagement`) and without code marked `[ExcludeFromCodeCoverage]`.
* The minimum is **95%**, set by `MINIMUM_LINE_COVERAGE` in `.github/workflows/ci.yml`. A pull request into `master` can only be merged once the **Build and test** check passes.

To see coverage locally:
```
dotnet test --project Tests/TBS.Tests.csproj --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory TestResults
```
Then open `TestResults/coverage.cobertura.xml` in a coverage viewer (for example [ReportGenerator](https://github.com/danielpalme/ReportGenerator)), or run `./.github/scripts/report-coverage.ps1 -ResultsDirectory TestResults` in PowerShell for the same summary CI prints.

## AI rules
What the AI buys is set by `Content/AI/Purchase.json` in the game's folder (`UI/Content/AI/Purchase.json` in the code), so it can be changed without recompiling. If the file is missing, the game uses the same rules built into the code; if it is invalid, the game uses those too and reports why (in the debug output, for now).

```jsonc
{
  // Checked in order: the first rule whose conditions all hold chooses what to buy.
  "rules": [
    { "if": { "canAffordMostExpensive": true }, "buy": "Any", "reason": "can afford the most expensive unit" },
    { "if": { "hasNoUnits": true, "enemiesHave": "Air" }, "buy": "Air" },
    { "if": { "outnumberedIn": "Land" }, "buy": "Land", "reason": "outnumbered on land" },
    { "buy": "None", "reason": "saving money" }
  ],
  // Tried in order when the building makes no affordable unit of the chosen kind.
  "fallback": [ "Land", "Any" ]
}
```
* **`rules`** (required): a list of rules. Each has:
  * **`buy`** (required): the kind of unit to buy: `Any`, `Land`, `Sea`, `Air`, or `None` to buy nothing.
  * **`if`** (optional): conditions that must all hold. Without it the rule always applies, and the **last rule must have no `if`**, so something is always chosen.
    * `canAffordMostExpensive`: `true` or `false`. Whether the AI has the money for the most expensive unit its free production buildings make.
    * `hasNoUnits`: `true` or `false`. Whether the AI has no units at all.
    * `enemyCanCapture`: `true` or `false`. Whether an enemy unit can capture buildings.
    * `enemiesHave`: `Land`, `Sea` or `Air`. The enemies (all together) have at least one unit of that kind.
    * `outnumberedIn`: `Land`, `Sea` or `Air`. The enemies (all together) have more units of that kind than the AI.
  * **`reason`** (optional): a few words saying why. It is kept with the decision (for tests and debugging) but not shown in the game.
* **`fallback`** (optional): kinds of unit to try, in order, when the building makes no affordable unit of the chosen kind (for example `Air` at a factory). `None` isn't allowed here.
* The AI buys the most expensive affordable unit of the chosen kind. Between units of the same price it prefers the highest attack, then the toughest, then the fastest; this part isn't in the file.
* Property names are case-sensitive; the kinds (`Land`, `Any`...) aren't. Comments (`//`, `/* */`) and trailing commas are allowed.

## Update notes
The [TBS wiki](https://github.com/EricSnow/tbs/wiki) has a page for every moderate or major update: what changed for players and in the code, newest first.

---
Last update: 2026-12-10, [AI purchase rules in a file](https://github.com/EricSnow/tbs/wiki/Update-2026%E2%80%9012%E2%80%9010-AI-purchase-rules-in-a-file)
