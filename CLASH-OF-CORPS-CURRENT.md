# Brotherton — Clash of Corps v0.1.1

Current user-supplied playtest baseline, received December 14, 2026 (US Eastern). This branch is separate from the smaller Brotherton division fight. Do not use the inherited division-fight documentation as the current Clash of Corps release instructions.

## Artifact pin

- Original archive: ANA-Clash-of-Corps.zip
- Exact size: 32,500,208 bytes
- SHA-256: b9419eb5f8936c21d3d080d928829621ccd39e2723ebeeeb748f2d64ea2f974d
- ZIP verification: all 272 entries readable, 255 regular files; no CRC errors.
- Manifest: Brotherton — Clash of Corps, 0.1.1, A Nation Asunder, Hex of Steel 8.5.2+, Buckner versus Crittenden, two divisions per side, 16 rounds. Enable HarmonyCore and disable other ANA mods.
- Contents: two native .sav scenario files (Confederate and Union), five compiled DLLs, CSV data, field-rules.txt, order-of-battle.txt, artwork and landscape.
- **Binary archive upload pending**: the review environment could inspect the uploaded ZIP but could not transfer its bytes to GitHub. This commit pins the baseline, not the executable release. Place the unchanged archive at `release/clash-of-corps/0.1.1/ANA-Clash-of-Corps.zip` and verify the hash above before marking available.
- Matching source for the exact archive has not been established. No live Steam/client playtest or save compatibility certification was performed. The field-rules file expressly describes the magnitudes as unbalanced by playtesting.

## Next pass: facing and field readability (proposals, not implemented)

1. Use the calibrated native facing rotation as the one authority. Draw a slim front edge and on-selection front/flank/rear arcs on the hex, without rotating the portrait; show hovered attack bearing and actual predicted modifier. Test all twelve half-face positions against actual combat and mirrored sides, movement, rotation, AI and reload. If native facing and saved facing disagree, fail visibly.
2. Make voluntary pivoting cost readiness/movement only if a reliable native action seam supports it, once per committed action; preview and cancel without mutation. First prove native AI can reorient legally. Fix directional fieldworks separately: natural terrain is all-around, prepared works have a fixed bearing and should not rotate with occupying infantry. Existing works and flank modifiers must not count the same bonus twice. Calibrate damage on integer HP outcomes before altering coefficients.
3. Display the existing 0–100 strain as four labeled states (Fresh/Worked/Worn/Spent), with a small meter, exact value and causes in the field desk. Keep native morale distinct. Current settings: full march +10, attack +12, attacked +5, short supply +10, bad weather +4; rest recovery 25 or 10 entrenched. Existing damage multipliers 1.00/0.93/0.84/0.74 are uncalibrated. Show projected recovery only from the actual resolver; do not invent a second fatigue resource. Verify one update per turn, save/reload and recovery while under fire.
4. Preserve division color links. Command: solid thin line for in-reach, dashed for stretched, broken for unavailable, clear arrow or HQ badge for army fallback. Supply: separate route stroke with wagon/ammo marker and dash pattern, trace actual supply path when available; do not imply a straight command link is a supply route. Selected division bright, others faded, one-click toggles and colorblind-friendly non-color signals. Keep fog of war intact.
5. Live gate: both sides, all bearings, works, AI turning, rest and attack previews, HQ movement/loss, severed supply, no-double-patch check across Ana.FieldRules and Ana.Brotherton.Field, save/reload, no hidden enemy info; play 16 rounds and capture screenshots at normal zoom. No claim of implemented behavior until verified.


## December 14, 2026 — Battle Line 0.2a source candidate

[Native add-on source, Windows build script and live acceptance checklist](clash-of-corps/battle-line/README.md). The add-on references the exact 0.1.1 Field DLL, whose public CLI interfaces and Harmony IDs were inspected. It adds front/flank/rear marks, four readiness pips and a visual adjacency cue for aligned friendly brigades. It leaves current combat, command/supply lines, maps and saves unchanged. It is separate from and does not replace the install baseline. Compile and Unity checks remain outstanding; the separately delivered browser visual laboratory passed selection, rotation, strain, side-switch and overlay-toggle smoke checks. The demo positions and supply traces are illustrative, not the native scenario.

The original executable ZIP remains the 0.1.1 baseline; binary transfer to this repository is still pending. No release promotion or save-compatibility certification.
