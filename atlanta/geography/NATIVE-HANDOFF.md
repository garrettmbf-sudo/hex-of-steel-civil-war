# Native Hex of Steel handoff

This supplements the approved [implementation plan](../DEVELOPMENT_PLAN.md). These are client acceptance cases, not evidence that the Atlanta scenario already exists.

Compile the registered terrain, rail, road, and **bank-specific crossing** data before adding Harmony gameplay patches. Keep the measured grid and historical features; the native pathfinder should enforce the features the atlas shows.

| First native fixture | What to prove in Hex of Steel |
|---|---|
| Rocky Face and Snake Creek | Infantry and artillery move differently on roads versus adjoining rough ground. Mill Creek and Dug Gap remain separate approaches. An army can reach Resaca via the Snake Creek road without an artificial pass through the ridge. |
| Resaca and Lay’s Ferry | Field batteries can use a legal crossing but cannot walk through river tiles beside it. A ferry work site is closed at the start. Test the stock destruction and repair flow and verify the art follows real bridge state. |
| Etowah and Bolton | Use the original corridor. Trace rail transport and resupply with a bridge intact, cut, and repaired. Infantry may keep moving where appropriate, but wagon crossings at Gillem’s and Milam’s cannot carry a train. |
| Campaign scale | Load the full 8,040-cell map in Windows Steam, both sides. Check the hex hitbox, road joins, bridge approaches, unit fit and texture streaming at three zoom levels. |

Chickamauga established that setting a Bridge flag on a River tile is not enough: the SDK still classified it as River. Its compiler switched those cells to actual Bridge terrain. That is the first native option for Atlanta, **not proof that a bridge cell enforces the intended direction**. Test every adjacent approach of each native crossing. If stock Bridge permits accidental flank entry, first try a bank-safe placement; only if the native geography cannot express it should a scoped hook consult the registered edge dataset. Keep the native pathfinder, combat, fog, HQ, saves, transports and orders. Check supply and AI in the stock client before adding separate ledgers or campaign commands.

The 10 road corridors and 9 registered crossing sites do not constitute the complete map. In particular, don't open off-board links or invent extra crossings to cover gaps in the evidence.
