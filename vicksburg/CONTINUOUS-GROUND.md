# Vicksburg 0.9 · Continuous Ground

This visual pass uses the Chickamauga material sheet and its continuous-world painting technique. Instead of stretching the previous atlas, it re-samples wood, loess, cultivated ground and water materials across the whole board. Ground texture does not repeat at hex boundaries. The Vicksburg terrain palette is cooler and less saturated than Chickamauga. The city gets finer roof, eave and wharf strokes; roads, rails and the earthworks stay separate in the source.

The 450-yard Assaults board is drawn at **6,000 × 6,540**. Its relief comes from the existing terrain heights and the earlier registered ravine shading. The existing shoreline painting supplies the river boundary. The new Campaign painting is **5,292 × 3,968**, based on the existing USGS height source and registered locations. The Atlas DLL samples terrain at 112 pixels per hex sprite (96 in 0.8). Native boards, hitboxes, locations, units and gameplay files are unchanged. Users with GPUs that cannot accept a new plate get the earlier plate if installed, or the native tiles.

The source reuses the project’s native locations, not a generative map. In particular, the Confederate works are in their existing nine registered positions. The scale of roofs, vegetation detail, and individual parapet silhouettes are interpretive. The cleared appearance near the lines follows the [National Park Service landscape description](https://www.nps.gov/vick/faqs.htm?fullweb=1); historical anchoring of major works follows the [NPS cultural landscape map and report](https://parkplanning.nps.gov/showFile.cfm?projectID=19204&sfid=62108#page=17). This is not a new survey.

## Install

Close Hex of Steel. Keep your working Vicksburg 0.8 installation and HarmonyCore. Merge the `ANA-Vicksburg` folders inside whichever terrain ZIPs you want. Both terrain ZIPs include the same replacement `Libraries/Ana.VicksAtlas.dll`; an existing 0.8 terrain file can stay in the folder as fallback. The new textures are independent of the optional Ten Named Counter Trial. Already installed counter faces remain untouched unless you apply that third ZIP. The existing experimental north-up option remains opt-in. The exported map previews are north-up and not Steam screenshots.

## Verification

The Atlas DLL builds against the pinned SDK. Both scale and world footprint were checked: 7,449 registered centers and 936,000 software seam probes. Assaults has the same 168 road and 27 rail edges; Campaign retains 397 road and 61 rail edges. No saves, unit rules, counters, or core game binaries are in the terrain ZIPs. Check visual clarity, performance and placement inside your live Steam installation before treating the 0.9 art as verified there.

For rebuilds use the existing source pack, the repository’s `tools/Art/Painted-Atlas-Source.png` and the `continuous-ground.py`, `build_plate.py` and `build_campaign.py` tools in `vicksburg/atlas`.
