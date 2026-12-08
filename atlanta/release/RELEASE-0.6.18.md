# Gates of Georgia 0.6.18 · North-up is standard

- **Already on core 0.6.15:** [Download the North-Up Update](../dist/Atlanta-0.6.18-North-Up-Update.zip).
- **First install, or core older than 0.6.15:** Download both Full Core ZIPs: [Part 1](../dist/Atlanta-0.6.18-North-Up-Full-1-of-2.zip) and [Part 2](../dist/Atlanta-0.6.18-North-Up-Full-2-of-2.zip). Extract both into the same Mods folder. No older core ZIP is needed.
- **Terrain:** Keep Painted Ground and the [0.6.17 illustrated north overlay](../art/illustrated-north/README.md) if they are already installed. They are compatible and unchanged. For a fresh install the linked terrain page has the atlas prerequisites.

Close Hex of Steel. Remove or disable **The Gates of Georgia - North-up Preview** if installed. It is superseded; loading both could apply duplicate camera hooks. Extract the chosen ZIP into the Mods folder and replace existing files. Enable **The Gates of Georgia - Atlanta 1864 Preview** and **HarmonyCore**. The gold-stitched **CHICKAMAUGA** flag and Sherman's U.S. flag are included in both downloads; no separate flag ZIP is needed.

## What changed

Both local Atlanta campaign scenarios open with Chattanooga above Dalton and Resaca. There is no orientation switch. The main map and minimap share the new compass direction; the camera input is remapped and the city labels, faction flags and counters are kept upright during rendering. Territorial outlines use the thinner, muted side colors. This applies to the two single-player Atlanta scenarios, not the editor, multiplayer, or other mods.

No scenario data, hexes, rail state, rules, or campaign saves were rewritten. You can resume a healthy save. If a pre-0.6.15 build already erased rails from your save, use a fresh campaign; this release does not guess which tracks were intentionally cut.

## Verification

The integrated runtime builds against the pinned Hex of Steel SDK. The offline tests check all 8,040 coordinate round trips, up/right input, minimap fit and the two scenario guards. Both install paths were verified to carry the same updated runtime and approved flags, and to preserve exact scenario bytes in the full core. [Test result and hashes](north-up-checks.txt).

Not run in Steam. On the first launch, check that Chattanooga is above Dalton; click a hex, pan up/right, click the minimap, and verify a city label, flag, and unit card are upright. Then reload a save to check the view stays north-up.
