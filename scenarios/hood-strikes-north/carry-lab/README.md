# Reilly carryover lab

This is a separate Union-only test for Hood Strikes North 0.7.1, not a change to its four regular scenarios. The disposable Columbia start ends after one round; either result presents the same Spring Hill lab map. There is no Franklin, Confederate carry, stock-core import, or campaign-wide treasury transfer here.

## Why this is separate

Hex of Steel 8.5.2 calls `Unit.NextScenario()` before loading the continuation. That resets HP and ammo. Stock core carry also adds an incoming reserve instance; it does not update a brigade already on the next board. The lab captures the exact Union Reilly counter by its original unit key before reset, then updates the existing authored counter at (15,27) before Spring Hill spawns it. If Reilly was lost, it removes the placeholder and clears the hex. No other roster member is touched. Keeping both counters non-core avoids stock append. The lab checks exact physical file names, scenario names, board sizes, human side, unit identity and an unambiguous destination before committing. It consumes its in-memory departure once, and the destination property bag persists a receipt against reapplication.

The first-turn stats hook preserves the live carried values across native scenario initialization. It does not reapply the original amount to a saved unit that has subsequently used ammunition.

## Rebuild and run the lab

Rebuild the 0.7.1 Field Edition first, following the sibling spring-hill instructions. From this directory, run `bash package.sh /absolute/path/to/rebuilt/field-edition` with the same .NET 8 and `HOS_SDK_REFERENCES`. The script reads the baseline compilers and their generated inputs, builds separately named maps in `work/`, and never edits the original package. Install the resulting ZIP as described in INSTALL.txt. No art or SDK files are in the add-on.

The automated fixture calls the SDK's native `Unit.NextScenario()` to show the stock refill, then applies and checks the original 4 HP / 1 ammo, the same counter ID and tile, duplicate/foreign scope guards, loss without resurrection, and a serialized receipt that blocks replay. The quick native map starts at 4 HP / 0 ammo and requires only one round. Its saved geometry, native roster placement and both result links are checked offline. The Steam UI and live save/reload are a separate gate.
