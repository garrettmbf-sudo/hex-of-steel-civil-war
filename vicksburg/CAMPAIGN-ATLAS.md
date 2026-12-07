# Vicksburg 0.4 · River to the Redoubts

The 2,000-yard Campaign map now uses a continuous relief plate, just as the 450-yard Assaults board does. Follow the Mississippi from Bruinsburg to the Vicksburg bend, or follow the Western railroad past the Big Black to Jackson and north to Canton. Clay roads and dark track have separate treatments. The three existing Big Black crossings show as a road bridge, a rail bridge and a ferry, not three identical tiles. Their art is interpretive and follows the modeled 1863 corridors, not a survey-grade reconstruction.

[The whole theater](Campaign%20-%20the%20whole%20theater.jpg) · [The Big Black and Champion Hill](Campaign%20-%20the%20Big%20Black.jpg)

The water, roofs and relief are art, not a new movement layer. All 397 authored road edges and 61 rail edges are traced; turns are softened through their actual hex boundaries. No additional waterways, crossings, depots, fortification benefits, entrenchments, routes or scripted actions are granted by this update. Control, fog, selection, unit and objective overlays are native. When the game reports a destroyed bridge to the tile renderer, the extension leaves its native sprite in place rather than painting an intact bridge over it.

The existing April 30–July 8 Campaign, the Assaults board and the finite-siege rules are byte-identical to the previous build. This is not a new campaign, a difficulty rebalance, or a tactical handoff. The art loader holds texture pages for one board at a time and rejects unrelated scenarios or mismatched plate sizes. If a plate is missing, its board uses the original tiles; the other can still use its atlas. Both remain local-only, optional HarmonyCore graphics.

## Install

**If 0.3 is installed:** close Hex of Steel and merge the update archive’s `ANA-Vicksburg` folder into the existing same-named folder. Let it replace `Libraries/Ana.VicksAtlas.dll` and add `Landscape/Vicksburg Campaign Atlas.jpg`. Keep `Landscape/Vicksburg Assaults Atlas.jpg`. No duplicate atlas DLL.

**Fresh install:** use the full 0.4 archive and the steps in [Start here](README.md). HarmonyCore is required for all optional DLLs, but not the stock scenario files. Enable Vicksburg on its own first.

## Verification

The extension compiled against the pinned official modding SDK with zero warnings. Geometry tests matched 4,599 Campaign centers and 2,850 Assaults centers, with 936,000 aggregate software raster probes and checks for all four exact scenario scopes. The artwork generator checked reciprocal edge masks. The static plates are **not** Windows Steam screenshots. Live rendering, fog, zoom, bridge sprite and switching between map scales still need a Steam run. To reproduce, run `python atlas/build_campaign.py PATH/TO/0.1-SOURCE OUTPUT` using Pillow, NumPy, SciPy and pyproj. Run the existing `atlas/check/AtlasCheck.csproj` using `native-maps.json` from that source archive.
