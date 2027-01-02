# Saved games

A saved game is one JSON file in `%LOCALAPPDATA%\TBS\Saves`, named after the save. It holds the whole game, including the map, so it can be copied to another computer or attached to a bug report by itself.

The game also saves itself at the start of each person's turn, as `Autosave.json` (#179). It is an ordinary saved game in this format, replaced each turn and deleted when the game is over; players can't give their own saves that name.

Unit statistics are not in it: units are saved by type, so a loaded game uses the prices, ranges and damage of the version of TBS that loads it.

## Example

```json
{
  "version": 5,
  "map": "1W1 - Spann Island",
  "day": 3,
  "currentPlayer": 1,
  "players": [
    { "colour": 1, "money": 1000, "isAI": false, "boughtCaptureUnit": false, "defeatReason": null, "team": "Eagles" },
    { "colour": 2, "money": 2000, "isAI": true, "boughtCaptureUnit": false, "defeatReason": null, "team": null }
  ],
  "terrain": [ "600", "000" ],
  "buildings": [
    { "type": "Headquarter", "x": 1, "y": 0, "owner": 1, "homePlayer": 1, "neutralizedBy": 0 }
  ],
  "units": [
    { "type": "Lander", "owner": 1, "x": 0, "y": 0, "life": 100, "ammo": 0, "gas": 50, "moved": false, "defending": false, "cargo": [ 1 ], "rank": 0 },
    { "type": "Infantry", "owner": 1, "x": 0, "y": 0, "life": 80, "ammo": -1, "gas": 50, "moved": false, "defending": false, "cargo": [], "rank": 1 },
    { "type": "Tank", "owner": 2, "x": 2, "y": 1, "life": 60, "ammo": 5, "gas": 50, "moved": false, "defending": true, "cargo": [], "rank": 0 }
  ],
  "unitsOnMap": [ 2, 0 ],
  "allowedUnits": [ "Infantry", "Tank" ],
  "fog": false,
  "dayLimit": 15,
  "captureLimit": null
}
```

## Fields

Every field is required, except `allowedUnits`, `fog`, `dayLimit`, `captureLimit` and the units' `rank`. Player numbers start at 1; columns (`x`), rows (`y`) and indexes start at 0.

| Field | Meaning |
| --- | --- |
| `version` | Version of this format, now 5. Version 4 had no `dayLimit` or `captureLimit`, version 3 no `rank` either, version 2 no `fog` either, and version 1 no `allowedUnits` either. |
| `map` | The title of the map the game started from, used to suggest a name when it is saved again. The map itself is in the fields below. |
| `day` | The day, from 1. |
| `currentPlayer` | Whose turn it is: always a human player who is still in the game. |
| `players` | 1 to 4 players, in turn order. |
| `terrain` | The map's rows, with one character per tile, as in map files (`0` plains, `1` road, ...; see `GameData.CreateTerrains`). |
| `buildings` | Each player's buildings in the order they got them, then the neutral ones. |
| `units` | Each player's units in the order they got them, including those aboard a carrier. |
| `unitsOnMap` | Indexes in `units` of the units on the map. Every other unit is in one carrier's `cargo`. |
| `allowedUnits` | The only units that can be bought, by their names in `Units.json`. `null`, or left out, when the map allows them all. |
| `fog` | Whether the game is played with fog of war: each player sees only the enemy units their side's units see. `false`, or left out, for a game without it. |
| `dayLimit` | The last day of the game: when the last player still in it ends their turn that day, the side with the most buildings wins, and a tie between the leaders is a draw. 1 or more, and no earlier than `day`; `null`, or left out, for no limit. |
| `captureLimit` | The number of buildings a side wins with as soon as it owns them. A team's buildings count together, and a neutralized building counts for no one. 1 or more; `null`, or left out, for no limit. |

**Players**

| Field | Meaning |
| --- | --- |
| `colour` | 1 to 5. |
| `money` | Money to spend. |
| `isAI` | Whether the computer plays it. |
| `boughtCaptureUnit` | For the computer: whether it bought a unit that can capture on its last turn. It then waits a turn before buying another. |
| `defeatReason` | Why the player is out, in the language the game was played in, or `null` while they are in. |
| `team` | `Eagles`, `Cobras`, `Wolves` or `Bears`. `null`, or left out, when the player is on no team. |

**Buildings**

| Field | Meaning |
| --- | --- |
| `type` | `Headquarter`, `City`, `Factory`, `Port` or `Airport`. |
| `owner` | The player who has it, or 0 when neutral. |
| `homePlayer` | For a headquarters, the player who started with it, whoever has it now; otherwise 0. |
| `neutralizedBy` | The player whose capture made it neutral this round (it shows as being captured), or 0. |

**Units**

| Field | Meaning |
| --- | --- |
| `type` | The unit's name in `Units.json`. |
| `life` | 1 to 100; the game shows tenths, rounded up. |
| `ammo`, `gas` | What is left. `ammo` is -1 for a unit without a main weapon that uses it. |
| `moved`, `defending` | Whether the unit is done for the turn, and whether it is defending. |
| `cargo` | Indexes in `units` of the units aboard, in the order they boarded. |
| `rank` | The unit's rank as a veteran: one for each enemy unit it destroyed, from 0. `0`, or left out, for a unit that has destroyed none. A rank above the highest in `Ranks.json` loads as the highest, so changing that file doesn't break saved games. |

The order of buildings and units matters: the computer plays and buys in that order, so keeping it makes a loaded game go on exactly like the original.

## Loading

The game checks a file before using it, and refuses one that is incomplete or doesn't make sense, with the reason.

**When the format changes,** raise `SavedGame.CurrentVersion`, and keep older files loading by converting them in `SavedGameJson.Read`. A file from a newer version than the game is refused with a message saying so.
