_Update 2026-12-18: The AI heads for the nearest building_

* **The bug:** AI units that can capture sometimes walked to a building further away than the nearest one. The worst case found by calculation was on "1C3 - Air ace!": a walk of 30 instead of 18.
* **Now:** they head for the building that takes the least movement to reach, as they were meant to. Buildings another unit is already heading for are still left to it.
* **In code:** a path search returned its own working `Node`s, and the next search wiped their costs, so the AI compared a building's real cost with a wiped one (#132). `AStar` now returns read-only `PathStep`s, and `Node` is internal. `GameSession.MovePath` is a list of `PathStep`s, which also corrects the path length in the debug overlay when an enemy can only be reached through a friend's tile.

[Back to the update notes](Home#update-notes)
