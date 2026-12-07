# Atlanta 0.5.2 — Two integration fixes

## 1. Supply had a second bottleneck

The original scenario's rail rules could report an open route while the stock treasury still could not afford replenishment. The shipped 0.5 native saves started **both** armies at zero credits, and Chattanooga and Ringgold together produced only **nine Federal credits per day**, against 35 on the Confederate side. Stock Hex of Steel charges from the treasury when it replenishes ammunition, autonomy and strength. Empty treasuries can therefore prevent a unit from resupplying even when the supply path is good.

Fresh 0.5.2 openings start at **72 Federal / 48 Confederate credits**. Chattanooga's allocation is 54 of the **57 Federal depot credits per day**; Confederate depot income remains **35**. They are provisional game values, not historical quantities. The allocation is tied to the named native railhead, not a permanent allowance granted independently of the city. Captured depots still don't generate a cash reward, and credits are not a substitute for the stock local supply route or the Atlanta reserve rules. There is no second budget and no change to the engine's unit prices.

**New starts only:** current saves retain their budgets and income figures. The update does not rewrite a live treasury.

## 2. A failed deployment could spend an arrival

The stock single-event method spends the one execution before verifying registration and final occupancy. The old wrapper restored the original entry coordinates but not the execution count. A late rejection could leave an unprocessed event at zero executions indefinitely. The extension now confirms actual issuance in the receiving native roster before closing the event. If no unit was registered to that roster, the event remains pending. An existing native unit with the same exact formation key seals the event instead of creating a second copy.

**Works with existing 0.5 saves:** the original keys, coordinates, eligibility dates and ledger formats are unchanged. Recognized old events that still exist with zero executions and an unprocessed action can retry. Already removed events are not recreated. The extension does not grant the reinforcements without HarmonyCore, bypass captured approaches, or replace stock spawning.

## Install and verification

Close the game and merge **The-Gates-of-Georgia** into the Mods directory, replacing the supplied files. This is the current 0.5 package with both native scenarios, the audit fixes and the matching 43 printed counters included. Keep the separately installed Painted Ground add-on; it still recognizes the same maps. Select either **GOG - Atlanta 1864 - Campaign Return Preview** scenario for the new-start economy. Use HarmonyCore and Complex Supplies for the full supply and event features.

419 offline checks passed, including six native-debit recovery cases and exact economy totals. The readback check compares the project-authored old and new ZIP files by pinned SHA before reading the saves; it checks the stored treasury, map identity, rail and bridge totals, and six dated events on both sides. It is not a general reader for external saves. No live game, FPS or campaign-balance test was performed.
