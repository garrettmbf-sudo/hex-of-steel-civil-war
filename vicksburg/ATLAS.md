# 0.3 · The Bluff Atlas (Assaults)

For the current 0.4 install and the separate **Campaign** atlas, see [River to the Redoubts](CAMPAIGN-ATLAS.md). The scope and setup below describe the original 0.3 release.
**For the two Vicksburg Assaults scenarios, Union and Confederate.** Requires the separately installed HarmonyCore and the native Vicksburg mod, with no other conflicting faction mod enabled.

- **Read the whole landscape.** The Mississippi, period shoreline, bluff relief, streams, fields and woodland now continue across hex boundaries instead of repeating the same colored tiles. The existing rail and road lines retain their authored geographical trace.
- **Read the defended ground.** The defensive line follows the project’s registered historical trace, and the nine named works are drawn on their existing gameplay hexes. The earthen silhouettes are interpretive, not surveyed traces of each fort’s exact shape. Roofs and wharves are registered scenery, not additional towns, ports, cover or crossings.
- **No rule changes in 0.3.** All four native saves are byte-identical to 0.2. Units, elevation, roads, movement, fire, cover, command and siege rules are unchanged. Zoom, fog, selection, border and unit rendering belong to Hex of Steel. Use the hex inspection rather than the painting to adjudicate a shoreline or road edge.
- **Optional and scoped.** Only the exact two 60×48 local Assaults scenarios replace the tile sprite. Editors, multiplayer, PBEM and the large Campaign board use their existing terrain art. Failed load restores native art. The burned bridge fallback preserves the stock destroyed bridge sprite wherever applicable.

## Install
For a **0.2 install**, close Hex of Steel. Merge the update ZIP's `ANA-Vicksburg` folder into your existing `ANA-Vicksburg` local mod folder. The new files are `Landscape/Vicksburg Assaults Atlas.jpg` and `Libraries/Ana.VicksAtlas.dll`. Do not nest the mod directory. Make sure HarmonyCore is enabled. To revert, close the game and remove just those two files.

For a clean start use the full 0.3 archive. Copy the `ANA-Vicksburg` folder under the game's local MODS folder and then copy all five DLLs from the archive's `Optional-Harmony/Libraries` into `ANA-Vicksburg/Libraries`. To play without the atlas, leave out only `Ana.VicksAtlas.dll`.

## Proof plates
[Whole battlefield](Assaults%20-%20whole%20board.jpg) · [City and eastern works with opening counters](Assaults%20-%20city%20and%20works.jpg) · [Bluff and parapet detail](Assaults%20-%20parapet%20detail.jpg)

The images are offline exports of the shipped art and scenario data, not live Steam captures. The DLL compiled against the same pinned modding SDK as 0.2. A managed check matched every terrain center and verified software-sampled seam coverage. The DLL has not been executed in the Windows Steam game. First live acceptance: zoom and pan through the bend, toggle the map grid and fog, move a brigade, reload a saved game, then switch to Campaign and verify that the graphics revert to normal.

## Reproduce
Under `atlas/`, build `Ana.VicksAtlas.csproj` with the pinned SDK library path, and run `dotnet run --project check/AtlasCheck.csproj -- PATH/TO/native-maps.json`. To compile the artwork run `python build_plate.py PATH/TO/native-maps.json PATH/TO/vicksburg-flat.webp waterfront.json PATH/TO/ANA-Vicksburg OUTPUT`. The first two inputs come from the 0.1 source archive. The new art uses only the project's own Foundry terrain and scenery. See the base README for its historical map and elevation sources.
