# Skins

A skin replaces some or all of the game's pictures with your own. You can have several and switch between them in Options. The game's own pictures never change, so you can always go back.

## Making a skin

1. In **Options**, choose **New skin from default**, type a name and choose **Create**. You get a folder with a copy of every picture in the game.
2. Choose **Open skins folder**, open your skin's folder, and change the pictures you want in any image editor.
3. Delete the pictures you didn't change. The game's own are used for anything a skin leaves out, also when a later version of the game changes them.
4. Back in **Options**, pick the skin under **Skin**, with Enter, a click, or the left and right arrow keys. **Default** is the game's own art.

The skin is used as soon as you leave Options, everywhere: on the main menu's background and in every game and map you open. After editing a picture of the skin you already use, start or load a game again to see it.

You can also make the folder yourself. The smallest skin is one picture.

## Where skins are

Each skin is a folder in `%LOCALAPPDATA%\TBS\Skins`, and the folder's name is the skin's name. Inside it, every picture has the same path and file name as in the game:

```
%LOCALAPPDATA%\TBS\Skins\
  Winter\
    Terrains\Medium\Plains.png
    Terrains\Medium\Wood.png
    Buildings\City.png
  Neon\
    Units\Big\Tank.png
```

* **Names** can't be longer than 100 characters, start with `#`, start or end with a space, end with a dot, or be a name Windows reserves, such as `CON`. A folder with such a name isn't listed.
* **Other files** are ignored, without a message: a `readme.txt`, but also a picture with a misspelt name. If a picture doesn't show up in the game, check its name and folder first.
* **A skin that is gone:** if you delete or rename the skin in use, the game goes back to its own art.

To **share** a skin, zip its folder. To use someone else's, unzip it into the `Skins` folder.

## What a picture needs

| | |
| --- | --- |
| Type | The same as the original: PNG, or JPEG (`.jpg`) for `Menu/Background` |
| Size in pixels | Exactly the original's (see the lists below). Unit pictures may also have all five colours |
| File size | At most 8 MB |

Transparent pixels are see-through. So are pixels in pure magenta (red 255, green 0, blue 255), which some of the original pictures use as their background.

Anything goes as long as the file fits: the game doesn't mind a skin that makes the map unreadable.

### When a picture can't be used

The game shows its own picture instead, and tells you once which files are wrong. It lists up to five; the log file in `%LOCALAPPDATA%\TBS\logs` has them all.

| Message | What to do |
| --- | --- |
| `Terrains/Medium/Plains.png: 48x48, not 24x24` | Make the picture the size given last. |
| `Terrains/Medium/Plains: must be a .png file` | Save it as that type. Renaming the file isn't enough. |
| `Menu/Background.jpg: larger than 8 MB` | Save it with more compression. |
| `Flag.png: can't be read` | The file is damaged, isn't a picture, or is open in another program. |

## The pictures

Many pictures are **sheets**: animation frames side by side, and versions below each other. Keep every frame and version in its place. `frames x versions` below is how the sheet is divided, so `3 x 16` is 3 frames across and 16 versions down.

This is also in the game's `Content/art.json`, which is what the game goes by.

### Terrain (`Terrains/Medium`)

A tile is 24x24.

| Picture | Size | Frames x versions |
| --- | --- | --- |
| `Plains`, `Ruins`, `Wasteland` | 24x24 | 1 x 1 |
| `Mountain` | 24x33 | 1 x 1; what is above the tile overlaps the tile behind it |
| `Mist` | 24x27 | 1 x 1; drawn over the sea, and taller than the tile like the mountain |
| `Beach`, `Reef`, `RoughSea`, `Wood` | 72x24 | 3 x 1 |
| `Sea` | 72x384 | 3 x 16 |
| `River`, `Road`, `Bridge` | 24x384 | 1 x 16; roads are drawn over plains, and bridges over water |
| `Cursor` | 48x24 | 2 x 1 |
| `Move`, `Attack` | 24x24 | 1 x 1; the tiles a unit can move to and attack |

The **16 versions** are the ways a tile can join its neighbours. The first has the same terrain on all four sides. For the others, add up the sides where it ends: 8 for the top, 4 for the right, 2 for the bottom and 1 for the left. Skip that many versions from the top. For example, skip 10 (8 + 2) for a road that goes left and right only.

### Buildings (`Buildings`)

`Airport`, `City`, `Factory`, `Headquarter` and `Port` are 96x240: 4 x 6. The versions are no owner, then red, blue, yellow, green and dark grey.

### Units (`Units/Big`, `Units/Preview`, `Units/Small`)

Every unit has three pictures with the same name:

| Folder | Shown | Size | Frames x versions |
| --- | --- | --- | --- |
| `Preview` | On the map and in the map editor | 72x48 | 3 x 2: red, then blue |
| `Big` | On the map while the unit is selected | 96x192 | 3 x 6: red from the side, the front and the back, then blue |
| `Small` | In the panel about the unit under the mouse | 96x192 | Like `Big` |

The game draws only the side view for now.

Most file names are the unit's name. The others are:

| File | Unit | File | Unit |
| --- | --- | --- | --- |
| `Inf1` | Infantry | `TransHeli` | Transport Copter |
| `Bazooka1` | Mech | `FightHeli` | Battle Copter |
| `Moto1` | Bike | `Missiles` | Missile Truck |
| | | `Rockets` | Rocket Truck |

**Player colours:** there are two ways to get yellow, green and dark grey units.

* **Let the game make them** from your red ones. It changes exactly these reds and leaves every other colour alone, so use them for the parts that should have the player's colour:

  | Red | Green | Blue | Hex |
  | --- | --- | --- | --- |
  | 232 | 184 | 152 | `#E8B898` |
  | 252 | 168 | 128 | `#FCA880` |
  | 240 | 144 | 96 | `#F09060` |
  | 236 | 92 | 60 | `#EC5C3C` |
  | 208 | 96 | 72 | `#D06048` |
  | 192 | 72 | 56 | `#C04838` |
  | 168 | 48 | 32 | `#A83020` |
  | 128 | 48 | 32 | `#803020` |
  | 80 | 40 | 32 | `#502820` |
  | 104 | 28 | 16 | `#681C10` |

* **Draw them yourself:** add yellow, green and dark grey below the blue ones, in that order. The picture is then 72x120 in `Preview`, and 96x480 in `Big` and `Small`.

### The rest

| Picture | Size | What it is |
| --- | --- | --- |
| `Menu/Background.jpg` | 1680x1050 | Behind the menus, the battle and the map editor; stretched to the window |
| `Menu/Arrow` | 22x56 | Beside a list of maps or saved games in a menu, pointing right; the game mirrors it for the left. 1 x 2: normal, then pressed |
| `Menu/Gradient` | 8x8 | The background of message boxes and their buttons, stretched |
| `Menu/Blank` | 4x4 | Darkens the screen behind message boxes, stretched |
| `Popup/Left`, `Popup/Right` | 7x20 | The ends of an entry in a unit's menu |
| `Popup/Mid` | 1x20 | Its middle, repeated to the width of the text |
| `Popup/LeftOn`, `Popup/MidOn`, `Popup/RightOn` | As above | The same for the entry under the mouse |
| `Fonts/Life` | 8x96 | The numbers on units. 1 x 12: the digits 0 to 9, then two the game doesn't use |
| `Star` | 12x24 | The defence stars of a tile. 1 x 2: off, then on |
| `Capturing` | 8x8 | On a building that is half captured, so it has no owner |
| `Flag` | 11x11 | After the name of a unit that can capture |
| `Shield` | 9x10 | On a unit that defends |

Text uses fonts, which a skin can't change. The game's `Content` folder also has pictures it doesn't use, such as `Terrains/Big`; a skin can't use those either.
