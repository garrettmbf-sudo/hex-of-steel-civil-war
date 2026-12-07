# Vicksburg 0.6 · The First Convoy

In 0.5, opening a road to a friendly depot immediately removed the local supply cap and morale penalty even when the city only received one or two loads. The first convoy now matters without undoing the siege in a day.

| City magazine | With an open route | With a closed route | Daily morale cost |
| --- | --- | --- | --- |
| Empty | No magazine issue until deliveries arrive | No magazine issue | 11 |
| 1–8 loads | 35% maximum local supply | 35% maximum local supply | 6 |
| 9+ loads | Normal local supply rules | 70% maximum local supply | None |

An open route adds up to four loads per daily round, less the demand of the current garrison. A heavy garrison that starts empty may need nine uninterrupted deliveries to rebuild its reserve. If the Union cuts the road again, the Confederate army keeps only what actually reached the city. Leaving more troops in the works helps hold the perimeter but makes recovery slower. An empty Confederate city no longer supplies troops as a stock depot. These rules apply to the Campaign and not the separate Assaults maps. They do not add an automatic surrender or change victory conditions.

The local cap applies to the existing city garrison scope: Confederate infantry and artillery within three hexes of the city. The Confederate dispatch distinguishes an open road from restored supply, and the final return records relief deliveries. The clock, native reinforcement schedule and save-ledger format are unchanged.

## Install
With Hex of Steel closed and the 0.5 conversion and HarmonyCore already installed, merge the update's `ANA-Vicksburg` folder into your installed mod. Only `Libraries/Ana.VicksSiege.dll` is replaced. For a clean install, see [Start here](README.md).

## Verification
The plugin builds against the pinned developer SDK with no warnings or errors. The 175 managed checks include rationing after reopening, reserve recovery, an interrupted convoy route, and save serialization. All four native scenario files and all other gameplay payloads are unchanged from 0.5. The Windows Steam runtime has not been exercised with this update.
