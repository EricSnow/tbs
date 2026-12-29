# TBS

## About
T.B.S. - Tiny Battle Simulacrum

A fan made Advance Wars style turn based strategy game using MonoGame and C#. It is also a learning experiment in making software that self-improves over time with AI tools.

## Authors
* Nicolas Faure (original)
* Eric Snow (forked update)

## License
The game's code is licensed under the [Apache License 2.0](http://www.apache.org/licenses/LICENSE-2.0).

The license doesn't cover the art: some of it comes from, or looks like it comes from, the Advance Wars games, which belong to Nintendo. [`ASSETS.md`](ASSETS.md) lists where each piece comes from, as far as it is known.

## Contributing
Contributions are welcome, from people and from AI tools and agents alike. Please follow the [code of conduct](CODE_OF_CONDUCT.md). Agents (and people) can find how work is planned, tested and reviewed in [`AGENTS.md`](AGENTS.md). Scheduled agents also work queued issues, audit the code nightly and tidy the open issues every morning: duplicates are merged and big issues split into sub-issues (see [`TASKS_WORKFLOWS_AGENTS.md`](TASKS_WORKFLOWS_AGENTS.md)), so check an issue's comments for where its content moved.

## Building and running
Needs Windows and the .NET 11 SDK.
```
dotnet tool restore
dotnet build TBS.sln --configuration Release
dotnet run --project UI/TBS.UI.csproj
```
Settings, saved games, skins and the maps you create or edit in the map editor are kept per user, in `%LOCALAPPDATA%\TBS` (saved games in its `Saves` folder, described in [`SAVE_FORMAT.md`](SAVE_FORMAT.md), skins in `Skins`, described in [`SKINS.md`](SKINS.md), and maps in `Maps`). The maps that come with the game (`UI/Content/Maps`) are never changed: editing one saves your own copy, which the game then uses instead.

## Installing and building
[`INSTALL.md`](INSTALL.md) explains how to get the game running: what you need (Windows, a Direct3D 12 graphics card and the .NET 11 SDK), how to build and run it, where it keeps your settings, and how to run the tests and measure code coverage.

New to programming? [`VSCODE_SETUP.md`](VSCODE_SETUP.md) goes through it all step by step with VS Code: what to install, getting the code, running the game, your first change and sharing it.

## AI settings
How the AI buys units can be tuned without recompiling, in `Content/AI/Purchase.json` in the game's folder (`UI/Content/AI/Purchase.json` in the code). The settings cover:
* whether it buys a unit that can capture first;
* whether it buys the most expensive unit when it can afford it;
* how far behind it must be before it aims to get ahead, and by how much;
* whether it shares its money between units;
* which grouping buys first on a tie;
* what it buys when no free building makes what it needs.

[`AI_SETTINGS.md`](AI_SETTINGS.md) explains each setting, how the AI uses them, example files, and what happens when the file has a mistake.

## Units and damage
Unit prices, movement, weapons and so on are in `Content/Units.json` in the game's folder (`UI/Content/Units.json` in the code), and the damage each unit does to every other in `Content/DamageChart.json` next to it. A comment at the top of each file explains its format. The game reads them when a game starts.

## Skins
You can replace the game's pictures with your own, without touching the game's files. In Options, **New skin from default** makes a skin to start from, and **Skin** chooses the one to use. [`SKINS.md`](SKINS.md) explains how to make and share one, and lists every picture.

## Update notes
The [TBS wiki](https://github.com/EricSnow/tbs/wiki) has a page for every moderate or major update: what changed for players and in the code, newest first.

---
Last update: 2026-12-26, [The AI weighs what an attack costs it](https://github.com/EricSnow/tbs/wiki/Update-2026%E2%80%9012%E2%80%9026-The-AI-weighs-what-an-attack-costs-it)
