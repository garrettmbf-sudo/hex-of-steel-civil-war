# Chickamauga · Diorama Ground

**Optional follow-up:** [Terrain Lens](TERRAIN-LENS.md) adds hover inspection and a lighter native move trace.
An optional terrain add-on for the two local 0.9.1 Chickamauga scenarios with HarmonyCore. It keeps the registered battlefield and uses one continuous hand-painted-style ground plate rather than a set of repeated hex illustrations.

Choose **HD** (4,713 × 4,682; needs a GPU that accepts a texture at least 4,713px wide) or **SD** (3,142 × 3,121). Close the game and merge the archive's A-Nation-Asunder folder into the installed Chickamauga mod. The add-on can be installed over Registered Ground and keeps its named-unit readout, counter shadows, and optional grid switch. It does not include counters, unit data or maps. No new campaign is required. Removing both Diorama JPGs restores the previous atlas if still installed; retain your existing copy of Ana.Landscape.dll if you want to undo the readout upgrade too.

- The sampled elevation surface gives Snodgrass Hill and the surrounding shoulders directional light. Crowns and contact shadows distinguish woods from fields at closer zoom; planted rows are clustered near the existing Kelly, Brotherton and Viniard clearings. Tree species, crop rows and stream-bank details are illustrative. The creek artwork represents the game's blocked corridor, not measured historical water width.
- Select a friendly unit to see the registered elevation in feet alongside native movement cost and protection. On this board, ordinary road cells cost 1, woods cost 3 with protection 20, and the registered crossings cost 2. The height figure describes the survey sample and does not add a new hill or combat modifier. Bridge damage, fog, selection, hitboxes, movement and counter sprites remain native.
- The angled preview is an offline render of the same plate. Gameplay stays flat to keep the hexes and counter registration exact.

## Build and check

From the repo root, run `python landscape-board/tools/paint-diorama.py tools/Data/Chickamauga.json tools/Art/Painted-Atlas-Source.png OUTPUT`. Use `diorama-preview.py tools/Data/Chickamauga.json OUTPUT` for the two previews and `verify-diorama.py tools/Data/Chickamauga.json A-Nation-Asunder/CSV OUTPUT landscape-board/src/GroundElevations.cs` for the offline checks. The SD plate is the HD plate resampled to the same lower-left registration at 20 pixels per Unity unit. Build the mod with the pinned official SDK from the existing Registered Ground release. Steam was not used for this pass.
