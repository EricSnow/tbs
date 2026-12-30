_Update 2026-12-30: Choose your keyboard shortcuts_

You can now change the game's keyboard shortcuts (#194).
* **Options → Key bindings** lists every shortcut with its key, for example "Next unit: Tab". Choose one, then press its new key, with Shift, Ctrl or Alt if you like. Escape cancels.
* **The shortcuts:** next and previous unit (Tab, Shift+Tab), take back the last move (Ctrl+Z), skip the computer's turn (Enter), scroll the map (arrow keys, in battle and in the map editor), and show the frame rate and the debug information (F3, F4).
* **One key, one shortcut:** a key another shortcut already uses is refused, and the game says which one uses it.
* **Fixed keys:** Escape, and the keys that move through the menus, can't be changed, so you can't lock yourself out of the menus.
* **Restore defaults** puts every shortcut back on its first key; so does **Reset to defaults** in Options.
* **Exact modifiers:** a shortcut needs exactly its Shift, Ctrl and Alt. Ctrl+Tab, for example, no longer selects the next unit.
* The **Take back last move** button shows the key you chose.
* Your keys are saved with your other settings and kept between games.
* In code:
  * **`TBS.UI.Input`:** `KeyCommand` (the commands), `KeyBinding` (a key with its modifiers, as text and back), `KeyBindings` (the defaults, the player's choices, refusing a key already used), `KeyCapture` (waiting for a new key) and `KeyboardTracker.NewPress(KeyBinding)` / `Pressed(KeyBinding)`. The screens ask `TbsGame.KeyBindings` instead of naming keys.
  * **`KeyBindingLabels`** writes the commands and keys in the player's language; the key names are MonoGame's.
  * **Settings format 4:** `GeneralSettings.KeyBindings` holds only the keys the player changed, so a command the player never changed follows the game's default if it changes. A missing or unreadable key gets its default, and a file that puts two commands on one key gets all the defaults.
  * **`KeyBindingsScreen`** is the new Options sub-menu.

[Back to the update notes](Home#update-notes)
