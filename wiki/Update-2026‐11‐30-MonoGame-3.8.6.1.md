_Update 2026-11-30: MonoGame 3.8.6.1_

* Upgraded from MonoGame 3.6 to MonoGame 3.8.6.1 (`MonoGame.Framework.WindowsDX`).
* Converted the project to an SDK-style `.csproj` targeting .NET 9 (`net9.0-windows`); MonoGame is now pulled from NuGet instead of a machine-wide install.
* Content is built automatically by the `MonoGame.Content.Builder.Task` NuGet package. The MGCB Editor is a local .NET tool pinned in `.config/dotnet-tools.json`.
* Removed committed content-pipeline build output (`Content/bin`, `Content/obj`) and fixed `.gitignore` so it stays out.

## Building
~~Requirements: the [.NET 9 SDK](https://dotnet.microsoft.com/download) (or newer) on Windows, plus the [DirectX June 2010 runtime](https://www.microsoft.com/en-us/download/details.aspx?id=8109) for audio and gamepad support. No separate MonoGame installer is needed.~~ See the .NET 11 section below.

```
dotnet tool restore
dotnet run --project UI/TBS.UI.csproj
```

To edit content, run `dotnet mgcb-editor UI/Content/Content.mgcb`. Visual Studio 2022 or newer can also open `TBS.sln` directly.

[Back to the update notes](Home#update-notes)
