# Atlanta 1864 · Illustrated Dalton–Resaca terrain 0.6.17

**[Download the 0.6.17 playtest overlay](../../dist/Atlanta-Illustrated-0.6.17.zip)** · [Ridges and gaps](ridges-and-gaps.jpg) · [Dalton depot and wagon crossing](bridge-and-depot.jpg) · [Offline checks](checks.txt) · [SHA-256](SHA256.txt)

## Install
1. Keep HarmonyCore and the [latest Atlanta core](../../release/RELEASE-0.6.18.md). Install all four [Ridges and Towns 0.6.16 parts](../ridges-and-towns/README.md) first if you have not already.
2. Close Hex of Steel. Extract this ZIP into `Mods`, overwriting the files in `The-Gates-of-Georgia-Ground`. Leave **The Gates of Georgia - Painted Ground** enabled. Don't reinstall older atlas patches over it. North-up is built into Core 0.6.18; leave the retired preview disabled.
3. Open either Atlanta 1864 Campaign Return Preview, or an existing healthy save. This is art-only; a new campaign is not needed. This update does not repair rail flags in saves previously damaged by the old core.

## What to look for
- At normal zoom start at **Mill Creek Gap west of Dalton**. Look for the continuous Rocky Face ridge and the road and railroad through its break. Pan south to Dug Gap and Snake Creek Gap for the most visible new relief and hardwood clusters.
- Zoom in at **Dalton** for the depot platform, freight crates and roof grain; then check **Resaca**, where the separate wagon bridge gets a timber deck with individual boards and posts. Its demolished sprite remains the old broken deck. The adjacent rail bridge and ferry are still separate.
- These are the new textures delivered to the renderer, not Steam screenshots. There are no changes to movement, supply, elevations, crossings, units or map geometry. This pass covers the **northern** playtest area and leaves the southern atlas unchanged.

## Art and reproducibility
The user-supplied refresh provided canopy, stone, shingle and timber paint swatches only. No reference geography, labels, counters, or bridges were pasted onto the map. Woodland placements use the native wooded tile list, screened away from roads, tracks, water, and state-specific art. Ridge shading samples the same registered elevation source as 0.6.16. Structures are illustrative.

With the unzipped 0.6.16 `Landscape`, its registered 30.94 m Dalton–Resaca [survey DEM](../ridges-and-towns/README.md), GDAL, NumPy, SciPy and Pillow:
```sh
python atlanta/art/illustrated-north/source/illustrate.py LANDSCAPE atlanta/ground/Resaca-Atlas-Layout.json atlanta/geography/registered-corridors.json DEM.tif OUT Atlanta-Illustrated-0.6.17.zip
python atlanta/art/illustrated-north/source/verify-refresh.py LANDSCAPE Atlanta-Illustrated-0.6.17.zip
```
The source contains the small extracted paint swatches used to reproduce the artwork. The original attachment is not distributed in the package. To undo the playtest update, re-extract the 0.6.16 atlas parts.
