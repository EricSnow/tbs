_Update 2026-12-01: Unit tests_

* Unit tests live in their own project, `Tests/TBS.Tests.csproj` (in `TBS.sln`). They use [MSTest](https://learn.microsoft.com/dotnet/core/testing/unit-testing-mstest-intro) (through `MSTest.Sdk`, pinned in `global.json`) and [FakeItEasy](https://fakeiteasy.github.io/) for fakes.
* The game rules moved out of the gameplay screen into `GameSession`, so they can be tested without a window. Code that touches the outside world goes through small interfaces that tests replace with fakes: `IFileSystem` (map files, settings, `Units.xml`), `IInputDevices` (keyboard, mouse, gamepad, touch) and `IGameActivity` (whether the window has focus).
* GitHub Actions builds the solution and runs the tests on every push to `master` and every pull request. Failed tests and code coverage are reported on the pull request and in the run's summary.

## Running the tests
```
dotnet test --project Tests/TBS.Tests.csproj
```
Add `--coverage --coverage-output-format cobertura` to also measure code coverage. Visual Studio's Test Explorer runs them too.

Test data comes from the game itself: `Units.xml`, the maps in `Content/Maps` and the `.resx` files are copied next to the tests.

[Back to the update notes](Home#update-notes)
