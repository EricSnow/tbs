# Installing TBS

TBS has no installer or downloadable release yet: you get the code, build it and run it. This page covers what you need, how to build and run the game, and how to run the tests.

**New to programming, or prefer to use VS Code?** [`VSCODE_SETUP.md`](VSCODE_SETUP.md) goes through everything step by step, from installing VS Code to sharing a change.

## Requirements
* **Windows**, with a graphics card that supports **Direct3D 12**. The game uses MonoGame's `WindowsDX12` platform, so it doesn't run on Linux or macOS.
* The **.NET 11 SDK** (`global.json` asks for 11.0.100 or later).
* **Git**, to get the code (or download it as a ZIP from GitHub).
* *Optional:* an editor. Either VS Code, where <kbd>F5</kbd> builds and runs the game ([`VSCODE_SETUP.md`](VSCODE_SETUP.md)), or Visual Studio, to open `TBS.sln` and run the tests from its Test Explorer.

Everything else comes with the build:
* **MonoGame 3.8.6.1** and the test libraries (MSTest, FakeItEasy) are NuGet packages, restored when you build.
* The **MonoGame Content Builder** tools (`mgcb`, and `mgcb-editor` for editing `UI/Content/Content.mgcb`) are .NET local tools listed in `.config/dotnet-tools.json`. Building the game restores them; `dotnet tool restore` does it by hand.

**Where packages come from.** Packages, the `MSTest.Sdk` SDK and the local tools come only from nuget.org: `nuget.config` maps every package to it, so a feed set up on your computer (a company feed, a local folder) can't stand in for one of ours. Each project also has a `packages.lock.json`, which records every package it restores, direct or not, with a hash of its contents. When you add, remove or change a package, a build updates the lock files (`dotnet restore --force-evaluate` refreshes them by hand); commit them with the change. CI restores in locked mode, so a lock file that doesn't match its project fails the **Build** step with error NU1004.

## Getting the code
```
git clone https://github.com/EricSnow/tbs.git
cd tbs
```

## Building and running
```
dotnet tool restore
dotnet build TBS.sln --configuration Release
dotnet run --project UI/TBS.UI.csproj
```
The release build puts the game in `UI/bin/Release/net11.0-windows/`; you can also start it from there with `TBS.UI.exe`.

Warnings count as errors, both on your computer and in CI: a missing XML doc comment, an unused variable or a namespace that doesn't match its folder stops the build until it is fixed. Only warnings about known vulnerabilities in packages (NU1901–NU1904) don't, so a new advisory can't break a build that didn't change. Both settings are in `Directory.Build.props`.

The game keeps your options in `%LOCALAPPDATA%\TBS\settings.xml`, and your saved games in its `Saves` folder, including `Autosave.json`, which it writes at the start of each of your turns. To uninstall, delete the folder you built the game in and the `%LOCALAPPDATA%\TBS` folder.

## Log files
The game writes one log file a day to `%LOCALAPPDATA%\TBS\logs` (such as `tbs-20261214.log`) and keeps the last 7. If the game crashes, it says so and points to this folder; attach the day's file to a bug report.

How much is logged is set in `%LOCALAPPDATA%\TBS\logging.json`, which the game copies from its default (`UI/Content/logging.json`) the first time it runs:
```json
{
  "Serilog": {
    "MinimumLevel": {
      "Default": "Information",
      "Override": {
        "TBS.AI": "Information",
        "TBS.Core": "Information",
        "TBS.UI": "Information"
      }
    }
  }
}
```
* Each entry under `Override` is an area of the game: `TBS.Core` (the rules, settings and maps), `TBS.AI` (the AI's decisions) and `TBS.UI` (the screens). A narrower area, such as `TBS.Core.Maps`, can be added too.
* The levels, from most to least detailed, are `Verbose`, `Debug`, `Information`, `Warning`, `Error` and `Fatal`. For example, `"TBS.AI": "Debug"` logs every purchase the AI makes, with the reason and the numbers it was based on.
* Changes apply the next time the game starts. If the file can't be read, the game uses `Information` everywhere and logs a warning saying why. Delete the file to get the default back.

## Running the tests
```
dotnet test --project Tests/TBS.Tests.csproj
```
Visual Studio's Test Explorer runs them too. Test data comes from the game itself: its `.json` files (units, damage, AI, logging and the list of pictures), maps, pictures and `.resx` texts are copied next to the tests, into `TestData`. The full list is under "Real game data used as test fixtures" in `Tests/TBS.Tests.csproj`; add a new data file there when a test needs it.

## Code coverage
* CI measures line coverage of the **game logic**: the `TBS.Core`, `TBS.UI` and `TBS.AI` assemblies, without the UI's screens and screen management (`TBS.UI.Screens`, `TBS.UI.ScreenManagement`) and without code marked `[ExcludeFromCodeCoverage]`.
* The minimum is **95%**, set by `MINIMUM_LINE_COVERAGE` in `.github/workflows/ci.yml`. A pull request into `master` can only be merged once the **Build and test** check passes.

To see coverage locally:
```
dotnet test --project Tests/TBS.Tests.csproj --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory TestResults
```
Then open `TestResults/coverage.cobertura.xml` in a coverage viewer (for example [ReportGenerator](https://github.com/danielpalme/ReportGenerator)), or run `./.github/scripts/report-coverage.ps1 -ResultsDirectory TestResults` in PowerShell for the same summary CI prints.

## Mutation testing
Coverage shows which lines the tests run, not whether a test would notice a mistake in them. [Stryker.NET](https://stryker-mutator.io/docs/stryker-net/introduction/) checks that: it makes small changes to the code (such as `<=` to `<`) and looks for a test that fails.

* The **Mutation testing** workflow runs it on `TBS.AI` and `TBS.Core` every Saturday at 3am Pacific. To run it by hand, use **Run workflow** on its page in GitHub's Actions tab. A low score fails nothing.
* Each run's summary gives the score and the changes no test noticed. The full HTML report is in the run's artifacts.
* `TBS.UI` is left out, because its screens have no tests.
* Two kinds of tests are left out (`test-case-filter` in `Tests/stryker-config.json`): `PlayerAIPerformanceTests`, which measure speed, and `WholeGameTests`, which play whole games. The whole games run most of the rules, so Stryker picked them for most changes and `TBS.Core` no longer finished within the workflow's 60 minutes (#159). A change that only a whole game would notice is reported as survived: a sign that the rule lacks a focused test.

To run it locally (about 3 minutes for `TBS.AI` and 25 for `TBS.Core` on CI; Stryker also needs the .NET 10 runtime):
```
dotnet tool restore
cd Tests
dotnet stryker --project TBS.AI.csproj
```
The report is written to `Tests/StrykerOutput`. The settings are in `Tests/stryker-config.json`.

When reading the report:
* **Survived** means no test failed. Decide whether the change matters: some make no difference to the game, or only change a log message.
* Changes to static values (such as `PurchaseGrouping.Air`) can survive even when a test checks them, because they are set once, before Stryker makes its change. The run's summary leaves them out; the HTML report doesn't.
