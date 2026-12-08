# Atlanta 1864 · Live Rail Supply (0.6.11)

[Download the 0.6.11 updater](../dist/Atlanta%201864%20-%20Live%20Rail%20Supply%200.6.11.zip) · [Checksums](../dist/SHA256-LIVE-RAIL-0.6.11.txt) · [Bridgehead update](BRIDGEHEAD-0.6.10.md)

Close Hex of Steel, merge the updater into an existing **0.6.10** Gates of Georgia mod, and leave HarmonyCore enabled. The patch changes only the gameplay DLL and manifest; existing saves and atlas art stay in place. This affects Complex Supplies only.

**A rail cut now matters before the next turn.** The native supply calculation checks the live railway from each side's supply origins, using friendly control, working rail bridges and a clear line. If the line is cut, a full downstream depot immediately drops from 100% to 70% of its normal source output on the next supply trace. That is the depot's output, not a promise of the percentage received by a particular unit. The game's distance, terrain, weather and encirclement rules still apply.

**Marching over a pontoon does not move a freight train.** The wagon bridge and Lay's Ferry can carry movement without restoring the Western & Atlantic rail feeder. Reopening the railroad restores full throughput immediately only if the depot still has full stocks and the whole feeder is usable. Already-depleted depots still wait for scheduled replenishment; newly captured stocks remain capped, and empty depots give nothing. Independent mobile supply units still operate under stock rules.

The saved reserve ledger still advances once per day. The live connectivity snapshot is local to one native supply query and is not stored in the save. No permanent supply bonus, additional depot, or change to campaign victory objectives.

[Offline verification](LIVE-RAIL-CHECKS.txt): 105 checks against the shipped native maps and SDK, including the Cartersville supply response to cutting or reopening the rail line at Resaca, 41 operation checks, and 483 baseline regression checks. The Steam runtime was not tested.
