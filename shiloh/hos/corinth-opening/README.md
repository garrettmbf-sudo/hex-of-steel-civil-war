# Shiloh campaign — Corinth departure terrain

First focused Hex of Steel map, prepared 13 December 2026. **Terrain/editor study, not a complete playable battle.** Nothing has been installed or changed in the existing game mods or saves.

## Opening and scale

Begin in Confederate-held Corinth on April 3, 1862, preparing the march toward Shiloh. This is an assembly/departure phase, not an invented April 3 Battle of Corinth. The later siege works and autumn Union redoubts do not belong in this opening.

The native map has **44 × 40 cells at 150 yards between neighboring centers**, north up, approximately **3.27 × 3.45 miles**. It focuses on the railroad crossover, town, departure roads and northern creek crossings. The whole Corinth–Pittsburg Landing route belongs in a campaign overview and successive focused maps; it should not become one enormous empty tactical board.

## What changed from Coffeeville

- Continuous illustrated landscape, rather than repeated square terrain texture or forest patches cut to hex edges.
- Original ink-and-watercolor-style spring tree/building details on a soft ground wash. Deliberately drawn, with restrained natural colors; no photorealistic landscape or cartoon terrain.
- Modern elevation informs shading and light contours. Actual gameplay uses native terrain classes, persistent MP costs and defense; **no elevation-based LOS implementation is claimed**.
- Exact inherited regional route centerlines remain separate from the artwork and native route graph. Roads and railways meet at the same places in the map and data. Buildings are kept off travel corridors.
- Creek channels remain passable land with an extra MP cost. Crossings have bridge graphics and matching native profiles.
- Native tiles are cropped from one continuous unlabelled master. Place names are a separate label layer, never mirrored with directional art. This also leaves a cleaner foundation for later brigade counters.

The overview and detail images are authoring previews, **not game screenshots**.

## Attached references: used as data, not instructions

The supplied ZIP passed CRC checks. It contains a self-contained browser campaign, a readme and a launch file; it is not a native HoS mod. The HTML was not executed and its launch instructions were not followed. Its operational rules, 2,000-yard grid, division strength estimates and arrival-day numbers were not imported as HoS rules.

Inert extraction retained 23 road/rail route definitions, 16 places, five regional creek traces, 22 landmarks and 38 farm points for future map selection. Only features intersecting this crop are used here. The original files and hashes are recorded in reference/provenance.json.

The supplied Thompson survey has north pointing to the **right**. The extracted geographic coordinates, rather than the image's page orientation, define the new north-up tactical grid. The source is a historical survey/reconstruction of the routes, not proof of every field or woodland boundary on April 3.

## Accuracy and limits

Road, rail, place and regional creek coordinates are inherited from the attached campaign's registration. They have not been independently surveyed at 150-yard resolution. USGS 3DEP supplies a modern landform reference; later earthmoving may differ from 1862.

The attached HTML itself identifies woodland coverage as interpretive. This build likewise labels woodland margins, fields, individual buildings and the small town street grid as interpretations. Farm plots are not claimed to be independently identified historical property boundaries.

The regional source calls its long drainage trace Phillips Creek; southern continuation / Bridge Creek naming needs local-map confirmation. The displayed Phillips Creek label is placed on the northern part of that trace. Further local survey tracing and small tributaries remain research work.

Sources supporting the opening context:
- [NPS: Shiloh and the April 3 advance](https://www.nps.gov/articles/shiloh.htm)
- [NPS: the rail crossover](https://www.nps.gov/articles/000/rail-crossover.htm)
- [LOC: supplied Thompson route map](https://www.loc.gov/item/99448459/)
- [LOC: Monterey–Corinth map for further local refinement](https://www.loc.gov/item/2008621634/)
- [USGS elevation service](https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer)

## Native delivery and checks

The staged folder candidate/ANA-Shiloh-Corinth contains the native .sav, named terrain CSV, individual transparent tile art and aligned labelled overlay. It has two player definitions, Confederate human / Union computer, but **zero deployed forces, victory objectives or campaign links**. Opening territory is Confederate-controlled throughout; no Union army is fabricated around Corinth.

Checks include the departure-road graph, connected rail crossover, all-land reachability, passable creek profiles, asset/CSV agreement and native hex adjacency. Compilation uses the current installed HoS assemblies, and read-back is restricted to the newly authored output. No game libraries are redistributed.

Native client/editor acceptance, actual unit pathfinding and counter readability are **NOT RUN**. Native file checks are not substitutes for those tests. This package should be opened as an editor terrain study after activating its mod; it is not ready to play as a completed scenario.

## Files and rebuild

- corinth-map-preview.jpg — annotated overview.
- corinth-town-detail.jpg — playing-scale town/rail detail.
- woodland-and-creek-detail.jpg — terrain closeups.
- corinth-terrain-master.jpg — continuous unlabelled art.
- terrain-details-original.png / ART-PROMPT.txt — original built-in image generation output and exact prompt.
- data/terrain.json — all authored cells, feature coordinates, route graph and uncertainty.
- reference/ — supplied-source hashes, extracted geography, copied public historical map and USGS elevation provenance.
- evidence/ — asset, terrain, native build and package verification.
- tools/ — extraction, geographic model, painter, native compiler and verifier.

Run tools/extract_reference.py and tools/fetch_terrain.py to refresh the references; the former expects the original supplied Desktop files. Then run tools/paint_map.py, tools/verify_terrain.py, tools/compile_native.py and tools/package_terrain.py. Python with Pillow and a .NET 8 SDK are required. SHILOH_DOTNET may point to a local dotnet.exe; HOS_MANAGED may point to the installed game's Managed directory. The fallback SDK location is the existing workspace cache. Do not load arbitrary existing saves into the compiler.

The native-map ZIP is a local deliverable in dist/. The repo records source/art/checks without uploading the supplied browser game or copyrighted game assemblies.

## Next campaign design

See CAMPAIGN-OPTIONS.md. Native HoS rules and verified Harmony extensions remain the sole gameplay foundation. The map and terrain are delivered here; brigade rosters, Confederate orders, adaptive Union AI, persistent consequences and actual campaign choices still require implementation and in-game testing.
