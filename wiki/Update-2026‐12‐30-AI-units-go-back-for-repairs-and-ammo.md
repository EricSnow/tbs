_Update 2026-12-30: AI units go back for repairs and ammo_

AI units used to keep "advancing" when they were out of ammo or nearly destroyed, and could block a bridge for the rest of the game (#177). They now go back to be repaired and resupplied (#201).
* **Who goes back:** a unit whose main weapon is out of ammo, even if it still has a machine gun, or one with 30% life or less.
* **Where to:** the nearest of its player's buildings that repairs and resupplies it, however many turns away: any of its buildings for a unit from a factory, its ports for ships, its airports for aircraft. A building with another unit on it doesn't count.
* **When:** before attacking, so it stops fighting. It still captures a building in reach first, and an aircraft low on gas still refuels first. On such a building it waits until it is fit again; [repairs cost money](Update-2026%E2%80%9012%E2%80%9030-Repairs-cost-money), so with too little it waits longer.
* **With no such building** it can get to, it fights on as before.
* **`Content/AI/Service.json`** sets the life with `goBackAtLife` (30 built in; 0 sends units back only for ammo). [AI_SETTINGS.md](https://github.com/EricSnow/tbs/blob/master/AI_SETTINGS.md#going-back-for-repairs-and-ammo-servicejson) explains it.
* In code:
  * **`ServiceDecision`** in `TBS.AI` takes a unit's life and whether it is out of ammo, and says whether it goes back; `ServiceSettingsReader` reads `Service.json`, and `DecisionFactory` registers it as `Service`.
  * **`AIUnitTurn.GoBackForService`** runs after `Refuel` and before `Attack`. It shares `NearestServicing` (until now `NearestRefuelling`) with `Refuel`.
  * **`SettingsJson.List`** names a file's only setting on its own in the "unknown setting" message.

[Back to the update notes](Home#update-notes)
