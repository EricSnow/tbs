_Update 2026-12-14: Damage chart in a file_

* The damage each unit does to every other now lives in `Content/DamageChart.xml`, next to `Units.xml`, so balance changes don't need recompiling. The values are exactly the ones the game had, and a test checks all 729 pairs.
* **Format:** one `<Attacker>` per unit, with a default for each grouping of defenders (`DefaultLand`, `DefaultSea`, `DefaultAir`) and an `<Against>` line for each defender that differs:

  ```xml
  <Attacker Type="Tank" DefaultLand="0/70" DefaultSea="9/0" DefaultAir="-">
    <Against Type="Infantry" Damage="0/75" />
    <Against Type="Gunboat" Damage="55/0" />
  </Attacker>
  ```

  * **Values:** each is `main/secondary`, the main weapon's damage then the secondary's, with `-` for a weapon that can't hit; a lone `-` means neither can.
  * **Overrides:** an `<Against>` line always wins over the default, and `-` there means "can't attack this unit".
  * **Fallback:** a missing or empty value falls back to the default, and a missing default means `-`. A new unit therefore needs only its defaults plus a line for each exception, not one against every other unit.
  * **Groupings:** follow `MovementType` in `Units.xml`. `Air` is air, `Ship` and `Transport` are sea, and the rest are land.
  * **Shipped defaults:** each is the most common value in its grouping. That brings the chart from 729 values to 81 defaults and 331 exceptions; land damage varies too much to shrink further.
* **Mistakes are reported.** A wrong file stops the game from loading the units, with a message that says where the problem is. Examples: a type that isn't a unit, a unit listed twice, an unknown attribute such as a misspelt `DefaultLnd`, or a value that isn't `main/secondary`.
* **In code:**
  * The static `UnitCreator` is gone. A `UnitCatalog` instance holds the unit definitions and the damage chart. The screens load one per game and pass it to the map, the session, the players and the AI. Each unit keeps the catalogue that made it.
  * Tests build their own catalogues (`TestData.Catalog()`).
  * `DamageChart.Read` reads the file. `UnitCatalog.Load` reads both files through `IFileSystem` and refuses DTDs in either.

[Back to the update notes](Home#update-notes)
