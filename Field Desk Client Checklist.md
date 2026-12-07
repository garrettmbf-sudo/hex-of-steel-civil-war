# Chickamauga Field Desk 0.8 live acceptance

Status: not yet run in the full 8.5.2 Steam client.

| Pass | Steps | Accept if |
|---|---|---|
| Clean baseline | Start fresh as both sides without a DLL. Capture startup log and one normal-zoom image. | Scenarios load; the board is not riddled with missing terrain, and the timed road is listed. |
| Field Desk startup | Add HarmonyCore and Field Desk only. Start a fresh match. | Both registration and battlefield-enablement messages appear; the new 0.8 asset-probe line shows zero unresolved terrain, movement clips and attack clips. |
| Interface sweep | Inspect infantry, Wilder, a battery and an HQ. Open history, extra stats, Field Orders and supply; advance a turn. | Painted field, woods and creek look correct at normal and close zoom; custom counters do not retain the extra stock backing; period icons and relevant stats show; modern buttons do not flash back; movement, resupply, tooltips and the end-turn button still work. |
| Roads and bridges | Move between known road and woodland hexes; test an unbridged creek and an intact crossing. | Native rules match the expected costs and restrictions; distinguish game overlays from incorrect terrain keys. |
| Round 18 | Test each side and each end holder from controlled saves. Reload before the rollover. | After both play round 18, Rossville determines the result in the absence of earlier major-objective victory. |
| Isolation | Exit to title and start an unchanged official scenario with the mod still active. | Stock modern art and controls remain as they were. |
| Known audio report | Save the first three round logs and reproduce attack and movement once for each of infantry, cavalry and battery. | Capture actual clip errors, if any; do not treat quiet animation as proof of absence. |

Keep the native screenshot, save and Player.log from the same build and trial. Report what was actually seen rather than extending an SDK pass into a Steam pass.
