_Update 2026-12-15: Units and damage chart as JSON_

The units and the damage chart are now in `Content/Units.json` and `Content/DamageChart.json`, instead of `Units.xml` and `DamageChart.xml` (#100). Every value is the same, so the game plays as before.
* **If you edited the XML files** in your game's folder, make the same changes in the JSON files. The game no longer reads the XML.
* **Format:** one object per unit, under its name. A comment at the top of each file explains the rest. As in `AI/Purchase.json`, comments and trailing commas are allowed.

  ```jsonc
  // Units.json (shortened)
  "Recon": { "price": 4000, "movementType": "TireA", "mainWeapon": null, "secondaryWeapon": "MachineGun", "canCarry": [ "Infantry", "Mech" ] }

  // DamageChart.json (shortened)
  "Tank": { "defaultLand": "0/70", "defaultSea": "9/0", "defaultAir": "-", "against": { "Infantry": "0/75", "Gunboat": "55/0" } }
  ```

  * `null` means no weapon, or that no building makes the unit. In the XML that was an empty text or a name starting with `!`.
  * The damage values and the way they fall back to the defaults haven't changed.
* **Mistakes are easier to find.** Messages name the unit and the property, and say what was expected: `Units.json: unit 'Mech': "price" must be a whole number, not "cheap".` A misspelt property in `Units.json` is now an error too, where the XML ignored it.
* **In code:** `UnitDefinitionReader` and `DamageChartReader` read the files, and `JsonDataFile` holds what they share. `UnitCatalog.Parse` replaces `FromXml`.
* **Still XML:** the player's `settings.xml`, which the game writes itself.

[Back to the update notes](Home#update-notes)
