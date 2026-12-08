# Atlanta 1864 · Bridge Approaches (0.6.9)

[Download the 0.6.9 updater](../dist/Atlanta%201864%20-%20Bridge%20Approaches%200.6.9.zip) · [Checksums](../dist/SHA256-BRIDGE-APPROACHES-0.6.9.txt) · [Previous update and pontoon art](BRIDGE-TRAINS-0.6.8.md)

Close Hex of Steel and merge the updater into the existing **0.6.8** Gates of Georgia installation. Leave HarmonyCore enabled. The updater only replaces the gameplay DLL and manifest. No map or save conversion, and no change to the optional terrain or pontoon artwork.

### Get the engineers to the river without stranding them there

An AI engineer heads first to a friendly, observed bank beside the worksite. It takes the final step only if the native movement list includes the closed span, the approach is clear, bank supply is at least 35%, and the crew can finish that move with at least one action and some stores left. If it can resupply on the bank but is not ready, it holds there. A cut line does not force it to stay at that position. Stock resupply, contact and movement rules still apply.

Stock AI uses a separate strategic pathfinder that rejects the closed deck even when it is the legal final destination for an engineer. The patch hands that planner only the validated, adjacent terminal step. It does not open the crossing for planning, waive the actual supply check on arrival, or move ordinary troops across a damaged span. A later supply cut can still leave a crew on the site unable to work.

### Explain a refused bridge order

The repair action now distinguishes the wrong detachment, missing wagon stores, a severed route, or a connected route below the required 35%. Refused work does not spend an action. The supply probe no longer leaves behind an AI request to buy a supply depot.

### Verification

[Offline results](BRIDGE-APPROACHES-CHECKS.txt): the pinned SDK build, 73 checks on the two shipped 0.6.7 native map files and engineering rules, 41 operational planning checks, and 483 general regression checks with the 0.6.6 authored fixture. The checks do not run the Steam UI or the full Unity turn coroutine. No live balance claim.
