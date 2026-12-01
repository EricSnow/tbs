# TBS

## About
Yet to find a correct name.

TBS is an Advance Wars style turn based strategy game using MonoGame and C#.

## Authors
* Nicolas Faure (original)
* Eric Snow (forked update)

## License
The game is licensed under the [Apache License 2.0](http://www.apache.org/licenses/LICENSE-2.0).

## Update 2017-10-26: Eric Snow
Wanting to learn more about MonoGame I pulled down TBS.  To start out I decided I would update the project to use the latest version of the framework.  All credit to Nicolas Faure for developing all of the TBS source code in the project this one was forked from.

* Updated to work with MonoGame 3.6 and Visual Studio 2017.  
* Moved content to use the MonoGame Pipeline Tool and the Content.mgcb file.
* Update Menu.spritefont to use Arial font rather than Segoe UI Mono which wasn't available on my system.

~~MonoGame 3.6 will need to be installed to get the MonoGame Pipeline Tool and to build this code:
http://www.monogame.net/2017/03/01/monogame-3-6/~~

## Update 2026-11-30: MonoGame 3.8.6.1
* Upgraded from MonoGame 3.6 to MonoGame 3.8.6.1 (`MonoGame.Framework.WindowsDX`).
* Converted the project to an SDK-style `.csproj` targeting .NET 9 (`net9.0-windows`); MonoGame is now pulled from NuGet instead of a machine-wide install.
* Content is built automatically by the `MonoGame.Content.Builder.Task` NuGet package. The MGCB Editor is a local .NET tool pinned in `.config/dotnet-tools.json`.
* Removed committed content-pipeline build output (`Content/bin`, `Content/obj`) and fixed `.gitignore` so it stays out.

### Building
~~Requirements: the [.NET 9 SDK](https://dotnet.microsoft.com/download) (or newer) on Windows, plus the [DirectX June 2010 runtime](https://www.microsoft.com/en-us/download/details.aspx?id=8109) for audio and gamepad support. No separate MonoGame installer is needed.~~ See the .NET 11 section below.

```
dotnet tool restore
dotnet run --project Windows/Windows.csproj
```

To edit content, run `dotnet mgcb-editor Windows/Content/Content.mgcb`. Visual Studio 2022 or newer can also open `TBS.sln` directly.

## Update 2026-11-30: .NET 11 and DirectX 12
* Retargeted from .NET 9 (which reached end of support on 2026-11-10) to .NET 11 (`net11.0-windows`).
* Switched graphics from Direct3D 11 (`MonoGame.Framework.WindowsDX`) to Direct3D 12, using MonoGame's new native backend (`MonoGame.Framework.Native` + `MonoGame.Runtime.Windows.DX12`, platform `WindowsDX12`). Window and input now go through SDL2 and audio through XAudio2.
* Full screen is now MonoGame's borderless full screen at the desktop resolution, so the game no longer depends on Windows Forms.
* Code audit fixes, including a crash in the map editor on maps with ships, the "Attack" option being missed on wide maps, and the currency symbol, which was saved in a legacy encoding. See the pull request for the full list.

### Building
Requirements:
* Windows 10 or 11 with a Direct3D 12 GPU (feature level 11_0 or higher).
* The [.NET 11 SDK](https://dotnet.microsoft.com/download/dotnet/11.0). Visual Studio 2026 or newer can open `TBS.sln` directly.

No MonoGame installer is needed, and the old DirectX June 2010 runtime is no longer required.

```
dotnet tool restore
dotnet run --project Windows/Windows.csproj
```

To edit content, run `dotnet mgcb-editor Windows/Content/Content.mgcb`.

## Update 2026-11-30: Win condition
* A player loses immediately when their HQ is captured. A player with no units also loses if they own no building that can produce units (Factory, Port or Airport), or if they can't afford any unit those buildings offer and have no income to save up for one. When one player is left, an overlay announces the winner and the day, and Enter returns to the main menu.
* On maps with 3 or 4 players, a defeated player's units are removed, their buildings become neutral and their turns are skipped until one player remains. If the human player is knocked out first, the game ends with a defeat message.
