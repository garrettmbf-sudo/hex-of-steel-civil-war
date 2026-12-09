# Chickamauga Counter Readability 1.0

An additive art upgrade for **A Nation Asunder — Chickamauga 0.9.1** in Hex of Steel. This work builds on Dotbot's integrated battle, original illustrated counter system and sprite sources, and the user's named portrait archive.

## What changed

- Re-rendered all **111 native counters** at 1024×1024 with the same footprint and lookup names.
- Main identity lettering uses 41-pixel bold condensed type on the renderer's 512-pixel working canvas (82 pixels in the exported PNG), versus the previous name line's maximum 26 pixels. Branch headings increased from at most 17 to 29 pixels. Long names have dedicated separate detail lines.
- Union counters use deep blue frames and a pale field behind dark uniforms. Confederate counters use deep burgundy fields, warm buff trim and a muted red heading, separating gray and tan uniforms from their backdrop. Figures retain their original color, with a fine light separation edge; the previous brown tint on Confederate artillery is removed.
- All **22 named HQs** use color cutouts from the same supplied portrait set, including Hood, Cleburne, Sheridan and Wood. Equal medallion dimensions and upper-bust framing replace the renderer's mixed sepia/source exceptions. Portrait pixels are not AI repainted.
- Officer names use surnames only, with initials or given names where different officers share a surname (King, Beatty, Johnson, Wood, Smith). Cleburne, Hood, Gist and other unique surnames carry no redundant given-name line. Van Cleve is spelled out. Colquitt is identified on Gist's brigade. Batteries show their state or artillery regiment; the modeled Virginia section and generic pieces remain explicitly representative or generic.

![Before and after](counter-before-after.jpg)
![Named color portraits](commander-color-proof.jpg)

These are exported-art proofs, not screenshots of the running client.

## Installation

Requires the already assembled 0.9.1 full mod. Close the game first. Back up `MODS/A-Nation-Asunder/Graphics/Units`, then copy the ZIP's `A-Nation-Asunder` directory into your local Hex of Steel `MODS` directory, merging folders and replacing the 111 matching PNGs. No maps, gameplay CSVs or existing DLLs are replaced. Reload the mod or restart the game to clear the texture cache.

Keep active mod order **HarmonyCore first, A-Nation-Asunder second**.

## Optional facing correction

The repository's separate [optional-facing folder](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/codex/chickamauga-readable-counters/counter-upgrade/optional-facing) contains `Ana.CounterIdentity.dll`, compiled against the user's installed Hex of Steel 8.5.2 managed assemblies and Workshop HarmonyCore. This DLL is not included in the art ZIP. Copy it to `MODS/A-Nation-Asunder/Libraries` only when ready to test it.

It applies after the native `UnitGO.SetUnitRotation` method and resets the **illustrated sprite's visual rotation** to upright. It never writes the unit's facing value or save data. It requires an exact Chickamauga scenario title, membership in the embedded 111-key roster, and a sprite named exactly `Country + " " + Unit.Name`; other scenarios, other add-on units, stock or NATO sprites, the map editor, PBEM and realtime multiplayer are excluded. Unloading recomputes rotation from the current native facing only for surviving owners still showing their matching deck sprite.

Build succeeded and 63 pure scope cases passed. **The live movement/attack/zoom test remains open; the DLL is deliberately separate from the art overlay.**

## Name audit and remaining historical work

`unit-display-names.csv` maps every native lookup key to the visible label, full display name, commander and formation. Native names retain their stable IDs so saves, event spawns and existing command rules continue matching.

The label clarification draws on the placement roster and the [U.S. Army Chickamauga Staff Ride Handbook](https://www.armyupress.army.mil/Portals/7/educational-services/staff-rides/StaffRideHB_Chickamauga.pdf), including its army organization appendices and the discussion of Colquitt leading Gist's brigade. This pass does not certify the entire battle OOB, arrival schedule or modeled effectives. Suggested next historical pass: reconcile all opening locations and arrivals with a chosen hour on September 19–20, and review Gist/Walker and Hood/Law/Kershaw command arrangements and the artillery selection. The original scenario combines forces for playability.

Suggested next visual pass: verify at normal playing zoom, compare light and dark counter options on the real terrain, reduce the oversized stock stat overlays if a safe scoped UI hook permits, and verify the facing correction through movement, combat, save/reload and both player sides.

## Rebuild and checks

Requires Python + Pillow and locally installed Arial Bold / Arial Narrow Bold (fonts are not redistributed). Run `prepare_sources.py` from this source directory to download the unchanged, pinned WebP figures and named color portrait handoff already present in the base repo. The script verifies their Git blob hashes and the individual portrait hashes before placing them in `source/Art` and `source/Portraits`.

```powershell
python prepare_sources.py
python build_counters.py --baseline 'PATH/TO/0.9.1/A-Nation-Asunder'
python verify_counters.py
.\build-facing.ps1
```

`verify_counters.py` verifies all native keys, all PNG dimensions/transparency/footprints, every label's measured fit, all 22 named portrait hashes against the handoff, and absence of gameplay files from the overlay. It cannot prove live client behavior.

## Credits and provenance

- Base scenario, procedural counter composition and illustrated figures: the existing A Nation Asunder project at commit `99b6970988c0033b802174d6f00b9a692de7637d`. See `source/Art/CREDITS.md` for upstream figure provenance.
- Color likenesses: user-supplied `portraits.zip`, selected by the existing `commander-assets/Chickamauga-Commanders-v1.0.1.zip` mapping and source receipts. Existing archive rights/terms apply; this pass grants no additional license.
- Counter layout, labels, palette, proofs, validation and optional rotation module: this counter readability pass, December 7, 2026.
