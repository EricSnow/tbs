_Update 2026-12-09: Unit colours for players 3 to 5_

Players with the yellow, green or dark grey colour now see their units properly everywhere (#26).
* **Fixed:** the unit picture in the information box (bottom left) was blank for players with colours 3 to 5. It now shows the generated colour, like the units on the map and in the build menu.
* **The generated colours stay for now:** unit art only has red and blue, so yellow, green and dark grey are made from the red art by shifting its colours when the game starts.
* **Hand-made art can replace them one sheet at a time:** a unit sheet that already has more colours (rows for red, blue, yellow, green, dark grey, in that order) is used as it is, and only the colours still missing are generated. #73 lists the art to make.
* In code:
  * `UnitColours.ColoursIn` counts the colours in a sheet from its size, and `ExtendSheet` only adds the missing ones.
  * The small sheets go through `UnitSheets.WithAllColours` too.
  * A test checks that every unit PNG has red, blue and a whole number of colours.

[Back to the update notes](Home#update-notes)
