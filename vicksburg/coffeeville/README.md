# Coffeeville — first terrain build

First proposed battle in the full winter-to-summer Vicksburg campaign: Coffeeville, Mississippi, December 5, 1862. This delivery builds the map and terrain, not a complete playable battle.

## Delivered

- Native Hex of Steel terrain/editor map, 40 × 32 hexes, 150 yards between neighboring centers, north up. Approximately 3 × 2.7 miles, with Coffeeville near the southern edge and room for the northern approach and flanking movement.
- Original generated pen/watercolor-style terrain art: realistic muted winter colors, bare-branched woods, pasture, harvested fields, clay roads, a single-track railroad and rural buildings. Terrain graphics and the smooth registered overlay come from the same model.
- 180 named persistent terrain profiles; 55 road hexes, 43 rail hexes and 59 passable creek hexes. Creeks add movement cost to land; none is a River or Sea tile. Two authored crossing tiles remain land.
- Coffeeville, Water Valley Road, Mississippi Central Railroad, Durden Creek and Cypress Creek place labels. Functional entry/exit labels are distinguished from historical place names. No decorative label is promoted into a victory objective.
- Source, checks, previews, a staged mod folder and a packaged terrain-study ZIP.

## Historical confidence

Geographic references: public USGS Coffeeville 1955 and adjoining Water Valley 1954 sheets, the modern 3DEP elevation service, and the state battle marker location. The neatline registration and traced road/channel positions are approximate. These are later landform references, **not an 1862 battle survey**.

Terrain heights use modern DEM sampling, but the game represents slopes through native terrain categories, movement costs and defense. This does not implement native elevation-based LOS. Cover/field boundaries and individual buildings are author estimates, not verified 1862 positions. No invented named redoubts or strong prepared works were added. Do not use the 1955 reservoir as Civil War geography; no reservoir/lake water tiles appear in this crop.

The detailed battle-account host could not be retrieved. The NHD stream query timed out; channel traces use the topo references instead. Source downloads and hashes are retained in research/downloads.json, with DEM service metadata and data alongside them. Historical troop deployments remain pending.

References:
- [State battle marker, recorded coordinates](https://www.hmdb.org/m.asp?m=173909)
- [USGS Coffeeville 1955 sheet](https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/HistoricalTopo/PDF/MS/62500/MS_Coffeeville_336857_1955_62500_geo.pdf)
- [USGS National Map elevation service](https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer)
- [Tilghman report transcription](https://www.coffeevillescrapbook.com/civil-war)

## Verification

The current installed Assembly-CSharp parsed all 180 terrain profiles with zero errors. Native geometry checked all 7,394 directed neighbor links. The freshly authored save serialized and read back with 1,280 cells, two players, zero troops and zero victory objectives. Persistent MP costs match the authored CSV, the road chain is connected, and every creek remains land. Seasonal art is locked per tile so December does not request snow artwork. Evidence is in evidence/.

Native client/editor acceptance: **NOT RUN successfully**. A game-window inspection attempt did not reach a stable game session; no game screenshot, in-client movement or balance claim is made. Existing mods and saves were not changed. The staged map is for the editor, not Start Scenario: it has no deployed armies or battle victory rules.

## Rebuild and contents

Run tools/build_terrain.py, then tools/compile_native.py from this workspace. Pillow and the existing local .NET toolchain are used. The compiler constructs new native objects and only reads back the file it just authored; it never deserializes an existing user save.

- data/terrain.json: geographic registration, features, all cells and explicit estimates.
- candidate/ANA-Coffeeville-Terrain/: game-format terrain study. Stage alongside other mods when testing; never replace ANA-Vicksburg with this folder.
- coffeeville-map-preview.jpg: annotated overview, not a game screenshot.
- terrain-contact-sheet.jpg: the twelve original art swatches, not twelve different gameplay rules.
- terrain-atlas-original.png and ART-PROMPT.txt: built-in image generation output and exact prompt. No photorealistic source textures or third-party game artwork were used.

Next: verify registration and labels in the actual editor, improve historically supported cover/roads from further evidence, then add an authentic Coffeeville roster, objectives, the scoped Union AI and tested campaign carryover. Terrain accuracy and playability remain separate acceptance checks.
