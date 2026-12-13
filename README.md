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
Settings and the maps you create or edit in the map editor are saved per user, in `%LOCALAPPDATA%\TBS` (maps in its `Maps` folder). The maps that come with the game (`UI/Content/Maps`) are never changed: editing one saves your own copy, which the game then uses instead.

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
## Installing and building
[`INSTALL.md`](INSTALL.md) explains how to get the game running: what you need (Windows, a Direct3D 12 graphics card and the .NET 11 SDK), how to build and run it, where it keeps your settings, and how to run the tests and measure code coverage.

## AI rules
How the AI buys units is tuned by `Content/AI/Purchase.json` in the game's folder (`UI/Content/AI/Purchase.json` in the code), so it can be changed without recompiling. Every setting is optional: a missing one keeps the value built into the game, and a missing file means all the built-in values. If the file can't be read or a value is wrong, the game uses the built-in values and says why in a message when a game starts.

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
The values above are the built-in ones.

| Setting | Values | What it does |
| --- | --- | --- |
| `buyCaptureUnits` | `true` or `false` | Buy a unit that can capture (Infantry, Mech, Bike, Recon) first, when the AI has fewer than there are buildings to capture. At most one every other turn. |
| `buyMostExpensiveWhenAffordable` | `true` or `false` | Buy the most expensive unit its free buildings make whenever the AI can afford it. |
| `getAheadWhenBehindBy` | 1 to 99 | The AI compares itself with its strongest enemy in each grouping: land, sea and air. Behind by this many units or more at the start of its turn, it aims to get ahead; behind by fewer, it just draws level. |
| `getAheadBy` | 0 to 99 | How many units ahead it then aims to be (0 means draw level). |
| `shareMoney` | `true` or `false` | When buying several units for one grouping, give each an equal share of the money (the cheapest unit if none fits a share). With `false`, it buys the best unit it can afford each time. |
| `tieOrder` | `Land`, `Sea` and `Air`, once each | Which grouping buys first when they want as many units. The most outnumbered grouping always buys first. |
| `fallback` | a list of `Land`, `Sea`, `Air` or `Any` | What to buy, in order, when no free building makes the units an outnumbered grouping needs (for example ships with no port) and no other grouping can buy. An empty list buys nothing. |

* Between units of the same price, the AI prefers the highest attack, then the toughest, then the fastest. This isn't in the file.
* Setting names are case-sensitive. `Land`, `Any` and the other kinds aren't. Comments (`//`, `/* */`) and trailing commas are allowed.

## Update notes
The [TBS wiki](https://github.com/EricSnow/tbs/wiki) has a page for every moderate or major update: what changed for players and in the code, newest first.

---
Last update: 2026-12-13, [AI purchase settings in a file](https://github.com/EricSnow/tbs/wiki/Update-2026%E2%80%9012%E2%80%9013-AI-purchase-settings-in-a-file)
