_Update 2026-12-13: Terrain defence reduces damage_

* The defence stars shown in the information box now count in battle. Each star of the tile a unit is attacked on takes off 10% of the damage for each tenth of life the unit has left, as in Advance Wars: a full-life unit in a wood (3 stars) takes 30% less damage; at half life, 15% less.
* Stars: Plains 1, Wasteland 2, Wood 3, Mountain 4, Ruins 1; every other terrain (roads, bridges, rivers, beaches, the sea, reefs, mist) 0. Every building gives 4 stars, whatever the terrain under it, as the information box has always shown.
* Air units (copters and planes) fly above the terrain and get no stars.
* It works both ways: a counterattack is cut by the attacker's own tile.
* Defending still takes a further 10% off, on top of the terrain.
* The AI scores attacks with the same rule, so it prefers targets in the open, and it skips attacks that terrain cuts under 10 damage.
* In code: `Unit.Damage` and `Unit.Attack` take the buildings as well as the terrain, and `Unit.DefenseStars` gives a unit's stars where it stands (`Building.Defense` for buildings). `GameSession`, `PlayerAI.AttackScore` and `AICapture.Threatened`/`Targets` pass the buildings through. The information box draws a building's stars from `Building.Defense`.

[Back to the update notes](Home#update-notes)
