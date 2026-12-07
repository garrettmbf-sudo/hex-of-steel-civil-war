# Atlanta 0.6.5 · Hold the ground, build the line

A line is now something an army has to hold and prepare. At six registered sectors, the **same supplied infantry formation** must be in the hex at two consecutive dawn checks with at least **level 2 native entrenchment** and **40% supply**. Leaving, losing sufficient supply, being replaced, or changing sides before completion breaks the work in progress. Neither a date nor a historic battle name starts construction.

Once built, the **ground** retains the works if the builder withdraws, is destroyed, or the enemy takes the position. They add **10 points to the hex's terrain-cover rating**, not 10 guaranteed points of damage reduction. The normal terrain type, movement cost, rail network, and personal entrenchment rules stay in place. Neither side gets free manpower or extra personal entrenchment. Either side can prepare or use the position. Fortifying these sectors is a choice about committing time, supplied infantry and ground, not an automatic retreat or campaign stage.

| Sector | Initial cover | Prepared ground |
|---|---:|---:|
| New Hope Church | 12 | 22 |
| Pickett’s Mill | 20 | 30 |
| Little Kennesaw / Pigeon Hill | 24 | 34 |
| Cheatham Hill | 0 | 10 |
| Johnston’s River Line near Turner’s Ferry | 0 | 10 |
| Atlanta’s southwest exterior line | 0 | 10 |

These are 2,000-yard sectors, not drawings of each period parapet. The [NPS Kennesaw nomination](https://npgallery.nps.gov/pdfhost/docs/NRHP/Text/66000063.pdf#page=87) and [Johnston’s River Line nomination](https://npgallery.nps.gov/AssetDetail/NRIS/15000222) ground the registered placements. The Atlanta sector represents part of the later exterior line shown on [the period siege map](https://www.loc.gov/item/2007626704/), not the earlier inner ring at Fort Walker. Turner’s Ferry is a dry line sector, not a new crossing. The full source register is in [later-works.json](later-works.json). The existing Dalton opening works are unchanged.

## Install

Start a fresh game with **HarmonyCore** and **Complex Supplies**. The 0.6.5 full ZIP replaces the mod folder. The smaller repository updater can instead be unpacked over an existing **0.6.4** installation, replacing the supplied files. Keep Manpower and Finite Manpower enabled for replacement rules. The Refit Priority patch is already included; do not apply its old DLL over this build. Existing saves do not acquire the new sites. Optional Painted Ground still works; the new works use the same small terrain overlay mechanism as the Dalton works.

## Verification and limits

The fieldwork readback checks untouched openings, identical movement after completion, included native and Painted Ground art, and native persistence after serialization. Rule tests check repeat callbacks, skipped days, interrupted construction, capture and reloading during construction. The existing production release checks are retained. No live Unity campaign, AI construction pattern, or balance claim. This does not add directional trenches, universal free construction on every hex, or a simulation of the labor used to build the original defenses.
