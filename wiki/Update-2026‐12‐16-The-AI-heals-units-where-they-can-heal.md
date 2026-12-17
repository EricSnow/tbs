_Update 2026-12-16: The AI heals units where they can heal_

The AI now sends a damaged unit only to a building that heals it (#111). Before, its damaged aircraft flew to a City, which never heals them, and stayed parked there.
* **Aircraft** go to an Airport in reach and wait there until they are healed. With none in reach, they keep fighting, like undamaged ones. On `1C3 - Air ace!`, which has no Airport, they always keep fighting.
* **Ships** follow the same rule with Ports. Units from a Factory still heal on any building their player owns.
* The healing rule itself hasn't changed.

In code: `PlayerAI.PlayUnit` uses `Unit.IsServicedBy`, the same rule as `GameSession.PassTurn`, instead of only checking who owns the building.

[Back to the update notes](Home#update-notes)
