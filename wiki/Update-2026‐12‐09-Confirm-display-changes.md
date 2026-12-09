_Update 2026-12-09: Confirm display changes_

Changing the resolution or full screen in **Options** can no longer leave you with a screen your monitor can't show (#9).
* **Choose, then apply:** **Full screen** and **Resolution** now only change what the menu shows (Enter, a click, or Left/Right). The new **Apply display settings** entry puts them into effect.
* **Keep or revert:** after applying, a box asks "Keep these display settings? Reverting in 5..." and counts down. **Keep** (or Enter) keeps them; **Revert** (or Esc), or letting the countdown reach 0, goes back to the previous resolution and mode.
* **Saving:** display settings are saved only once kept. Choosing a resolution and leaving Options without applying it keeps the old one.
* **Reset to defaults** still asks "are you sure?" and isn't timed: the defaults (800x480 in a window) always display.

In code:
* `TBS.UI.DisplayChoice` holds the chosen and the accepted (kept) `DisplaySettings` and steps through choose, apply, keep and revert; `TBS.UI.DisplayChangeCountdown` counts the 5 seconds. Both are unit-tested.
* `DisplayConfirmScreen` is a `MessageBoxScreen` with **Keep** and **Revert** buttons whose text counts down. `MessageBoxScreen` can now have its own button labels and change its text while open.

[Back to the update notes](Home#update-notes)
