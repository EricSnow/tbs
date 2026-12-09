_Update 2026-12-01: CI gates_

* A pull request into `master` can only be merged once the **Build and test** check passes. That check fails if the solution doesn't build, if any unit test fails, or if code coverage drops below the minimum.

## Code coverage
* CI measures line coverage of the **game logic**: the `TBS.Core`, `TBS.UI` and `TBS.AI` assemblies, without the UI's screens and screen management (`TBS.UI.Screens`, `TBS.UI.ScreenManagement`: menus and drawing, which need a running game) and without code marked `[ExcludeFromCodeCoverage]` (graphics calls and the MonoGame host).
* The minimum is **95%**, set by `MINIMUM_LINE_COVERAGE` in `.github/workflows/ci.yml`. Raise it as coverage improves.
* Each CI run shows the coverage overall and per class, as notices on the pull request and in the run's summary.

To see coverage locally:
```
dotnet test --project Tests/TBS.Tests.csproj --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml --results-directory TestResults
```
Then open `TestResults/coverage.cobertura.xml` in a coverage viewer (for example the [ReportGenerator](https://github.com/danielpalme/ReportGenerator) tool), or run `./.github/scripts/report-coverage.ps1 -ResultsDirectory TestResults` in PowerShell for the same summary CI prints.

[Back to the update notes](Home#update-notes)
