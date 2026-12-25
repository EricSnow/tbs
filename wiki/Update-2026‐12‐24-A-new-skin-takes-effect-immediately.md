_Update 2026-12-24: A new skin takes effect immediately_

Choosing another skin in Options used to change only the screens opened afterwards: the main menu's background and the message boxes kept the old pictures until you came back from a game or the map editor (#155).
* **Skins:** the new skin is used as soon as you leave Options, on the screens already open too: the main menu's background and the message boxes. Games and maps opened afterwards use it, as before.
* In code:
  * **`GameScreen.ReloadArt`:** a screen that keeps pictures loads them again when the skin changes. `ScreenManager.ReloadArt` asks every screen, between two frames.
  * **`TbsGame.ChooseSkin`** makes the new shared pictures, has the screens reload, then disposes the old ones, instead of keeping every skin's shared pictures until the game closes.

[Back to the update notes](Home#update-notes)
