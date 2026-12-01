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
Requirements: the [.NET 9 SDK](https://dotnet.microsoft.com/download) (or newer) on Windows, plus the [DirectX June 2010 runtime](https://www.microsoft.com/en-us/download/details.aspx?id=8109) for audio and gamepad support. No separate MonoGame installer is needed.

```
dotnet tool restore
dotnet run --project Windows/Windows.csproj
```

To edit content, run `dotnet mgcb-editor Windows/Content/Content.mgcb`. Visual Studio 2022 or newer can also open `TBS.sln` directly.
