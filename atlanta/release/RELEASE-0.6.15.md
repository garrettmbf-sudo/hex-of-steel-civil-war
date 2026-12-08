# Gates of Georgia 0.6.15 · Rail-load repair

- **On 0.6.14:** [small rail-load patch](../dist/Atlanta%201864%20-%20Rail%20Load%20Fix%200.6.15.zip).
- **On 0.6.4–0.6.13:** [one cumulative update](../dist/Atlanta%201864%20-%20Gates%20of%20Georgia%200.6.15%20Cumulative.zip).
- **First install:** [0.6.4 base](../dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip), then the cumulative update above.

Close Hex of Steel before overwriting the mod files. Keep HarmonyCore enabled. The optional painted atlas stays installed as before: four Resaca Atlas parts, then [River Line Atlas](../polish/CHATTACHOOCHEE-0.6.12.md) last.

**Start a fresh scenario for the visual check.** A save created after an older build stripped railroad flags may already contain the damage. This update does not guess which rails should be restored in that save, because that would also undo legitimate destruction.

**Faction flag upgrade:** [Army of Tennessee and Sherman’s command colors](../art/faction-colors/README.md). Apply this art-only ZIP after the core or cumulative update.

**Optional camera trial:** [North-up view preview](../art/north-up/README.md) is an offline-checked, separately enabled add-on. The default view is unchanged.

## What changed

Hex of Steel's startup refresh copies shared terrain definitions onto individual hexes. The common terrain definitions have Railroad disabled; the refresh overwrote the actual railroad flags authored on both Atlanta scenario maps. The atlas then deliberately fell back to plain tiles along that route, masking rivers, buildings and relief as well as track. The railroad loss was not just visual: the campaign's rail supply reads the same flags.

The update preserves each Atlanta hex's rail state across that one native refresh. It does not replace the native refresh, add rail to new hexes, or repair tracks the player cut. Both authored scenarios reproduced the loss offline against the SDK's real tile property copier. With the fix, all intact flags remained intact and a simulated saved cut stayed cut. [Offline checks](rail-refresh-checks.log) · [Checksums](SHA256-0.6.15.txt).

## Still open

The playtest screenshots exposed a **sideways live view**: Chattanooga is left of Dalton, and Resaca is farther right. The source artwork is north-up, but the native board displays the north–south campaign axis left to right. Do not rotate the atlas alone: that would offset roads and bridges from their playable hexes. A true north-up view needs the map presentation, pointer targeting, overlays, labels and counters validated together in Hex of Steel.

The existing relief, settlement art and close-zoom detail have not been redrawn by this fix. The SDK check does not run the Steam renderer or prove that the rail appears in-game yet. On a fresh Confederate start, the Western & Atlantic should read continuously from Chattanooga through Dalton to Resaca, without a band of blank hexes breaking the terrain. Verify again after save/reload.
