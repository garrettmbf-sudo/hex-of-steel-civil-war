# Gates of Georgia 0.6.14 · Steam playtest

- **Already on 0.6.13:** [Download small ferry traffic patch](../dist/Atlanta%201864%20-%20Ferry%20Traffic%200.6.14.zip).
- **On 0.6.4–0.6.12:** [Download the cumulative update](../dist/Atlanta%201864%20-%20Gates%20of%20Georgia%200.6.14%20Cumulative.zip).
- **First install:** install the [0.6.4 base](../dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip), then the cumulative update above. No intermediate patches are needed.

Close Hex of Steel and extract into Mods. On upgrade, merge with your existing `The-Gates-of-Georgia` folder and overwrite changed files. Keep HarmonyCore enabled. Existing 0.6.12 and 0.6.13 maps and saves are unchanged; start fresh if your save predates 0.6.12.

**Optional painted terrain:** with the game closed, install the [four 0.6.7 Resaca Atlas parts](../native/RESACA-0.6.7.md), then the [0.6.12 River Line Atlas](../polish/CHATTACHOOCHEE-0.6.12.md) **last**. It includes the Oostanaula art. If you applied the older Oostanaula Crossing Art ZIP afterward, reapply only River Line Atlas to restore the current loader. No campaign restart needed. If River Line is already last, leave your atlas alone.

## What changed

The Union planner could send a second division toward an occupied Chattahoochee pontoon, or choose one of two pontoons that shared a blocked landing. It now skips an occupied span or landing when the obstruction is visible. If the landing shared by Isom’s and Power’s is blocked, the planner can choose Pace’s instead, if that crossing is open, visible, safe and reachable. A division already on a span can still leave it when its landing is clear. No changes to the map, movement, bridge repair, supply or fog of war.

## What to try

Start the Confederate campaign, check normal and close zoom, and save and reload. At the Chattahoochee, contest the Bolton route and watch whether the Union can use another crossing and keep moving toward Atlanta without piling up at the landing. A turn number and screenshot are enough to report where something breaks.

## Verification

The bug reproduced on the packaged boards before the fix. Both passed the new checks afterward. Offline assembly yielded the same 114 mod files whether built clean, installed from 0.6.4 plus the cumulative update, or patched from 0.6.13. See the [offline test log](playtest-0.6.14.log) and [SHA-256 checksums](SHA256-GATES-0.6.14.txt).

The C# build and offline checks do not exercise Steam, Unity’s live movement code or the full native AI loop. Full-campaign balance and in-game visuals are still playtest items.
