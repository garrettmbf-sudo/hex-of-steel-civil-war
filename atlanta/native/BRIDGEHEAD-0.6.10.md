# Atlanta 1864 · Clear the Bridgehead (0.6.10)

[Download the 0.6.10 updater](../dist/Atlanta%201864%20-%20Bridgehead%200.6.10.zip) · [Checksums](../dist/SHA256-BRIDGEHEAD-0.6.10.txt) · [Previous bridge update](BRIDGE-APPROACHES-0.6.9.md)

Close Hex of Steel and merge the updater into an existing **0.6.9** Gates of Georgia installation. Keep HarmonyCore enabled. It updates the gameplay DLL and manifest only. No save restart or art reinstall.

- **Clear the span.** An AI engineer on an open registered bridge can step onto an adjacent, empty, friendly bank at its next eligible movement. It prioritizes the Union approach around Resaca when both banks are usable. There is no forced move into contact, free movement, or displacement of another unit.
- **Finish the crossing.** When Lay's Ferry is a viable alternative, the Federal divisions assigned to it check the observed landing as well as the deck. Once on a span they use an adjacent south-bank exit. Sweeny and Veatch then finish moving toward Calhoun instead of dropping their assignment as soon as they step off the bridge. If the ferry is cut behind them, the local route forward can still work. This does not grant a depot, supplies or a new victory objective.
- **Respect the map and the opposition.** Stock fighting, resupply, nearby captures and special orders still take priority. A quiet, otherwise stationary division can use a confirmed crossing if it has a legal move; the change does not let the general campaign planner cancel a stationary order. No change to pontoon or terrain art.

[Offline proof](BRIDGEHEAD-CHECKS.txt): 87 crossing, stock SDK and decision checks covering both native map files, 41 operational planning checks, and 483 baseline regression checks. Steam runtime and overall balance have not been tested here.
