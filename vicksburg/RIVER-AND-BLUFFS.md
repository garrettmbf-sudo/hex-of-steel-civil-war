# Vicksburg 0.10 · River and Bluffs

Install over the working Vicksburg 0.9 mod. This is for the **2,000-yard Campaign**, not the 450-yard Assaults scenarios. Close Hex of Steel, back up the existing ANA-Vicksburg folder, merge this archive's ANA-Vicksburg into the same folder, then start either Campaign scenario fresh. Keep HarmonyCore enabled for the atlas. Existing Campaign saves retain their original map and original atlas; the new atlas detects both corrected native water markers and does not paint over a prior Campaign. If the new texture is unavailable or too large for the GPU, the corrected Campaign uses native tiles, not the old shoreline.

## What changed

The period Mississippi bends around De Soto Point and runs below the waterfront again. The [1863 Fendall trace](https://www.loc.gov/item/99447421/) already registered for Assaults is projected directly to the Campaign's UTM 15N board. The map replaces the old channel in the Vicksburg reach, not just its artwork. The short connections into the inherited wider campaign waterways are modeled; the period trace is not a modern survey. The local land tile on the inner curve stays connected to the Louisiana side. No crossing into town is added.

Detailed USGS 3DEP relief makes the banks, loess bluff and inland ravines legible. The modern elevation supplement is art only; the period survey supplies the water. Vicksburg has a denser bluff city and representative landing slips; Jackson has a more compact inland capital and railroad townscape. Roofs, landing details and town footprints are illustrations, not surveyed individual buildings. The companion Campaign map marks regional river and rail directions; those labels are not off-board moves or new supply routes. See the [1863 campaign map](https://www.loc.gov/item/99447408/) and the [NPS register description of the bluffs](https://npgallery.nps.gov/pdfhost/docs/NRHP/Text/66000100.pdf#page=5).

## Verification

- Both Union and Confederate Campaign scenarios regenerated through the official SDK. All 4,599 centers, 397 road edges, 61 rail edges, three Big Black crossings, three operational works, seven depots and 27 arrivals retained. Seventeen hexes are now water, eight dry. Vaughn's start moved from the restored channel to an empty inland bluff hex; no other roster or start position changed.
- Jackson and Vicksburg remain 40.45 miles center to center; their playable rail route is 44.32 miles. Both native deadline outcomes checked. Neither 450-yard map is in this updater.
- Atlas is 5,292 × 3,968. Rebuild and geography checks use the 0.1 source pack, the 0.10 art sources, and the pinned Hex of Steel SDK. The 0.10 atlas extension compiles against the SDK. Steam play, GPU performance and saved-game switching have not been live-tested.

### Rebuild

Use Python with Pillow, NumPy, SciPy and pyproj. From the repository root, with the extracted 0.1 source archive at `SOURCE`:

```sh
python vicksburg/atlas/registered_bend.py SOURCE STAGE
cp -a SOURCE/input STAGE/
cp SOURCE/source/prepare.py STAGE/source/
python vicksburg/atlas/build_river_campaign.py STAGE OUT
python vicksburg/atlas/check_registered_bend.py SOURCE "OUT/Vicksburg Campaign River Atlas.jpg"
```

The compiler expects `STAGE/A-Nation-Asunder` to contain the Vicksburg native asset folder from the 0.1 mod (named `ANA-Vicksburg` in the distributed ZIP). Run `dotnet run --project vicksburg/tools/NativeCompiler -- SDK-LIBRARIES STAGE` and ship **only the two Campaign scenarios**. Build the atlas project with `-p:HosSdkReferences=SDK-LIBRARIES`. Both use the SDK from Example-Mod-Harmony revision `c8895ff16f10d4131004b60fc0251f8e6cc28190`. The detailed river city relief sample is from [USGS 3DEP](https://www.usgs.gov/3d-elevation-program); it is included here in decimeters with its geographic pixel registration.
