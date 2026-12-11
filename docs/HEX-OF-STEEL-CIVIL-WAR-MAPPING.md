# Building Civil War maps that look and play correctly in Hex of Steel

Prepared for Claude and the Atlanta project, 11 December 2026. Applicable to other Civil War theaters after remeasuring their geometry, scale and game-version contracts.

## Start here

Build one authoritative map dataset, then generate **native gameplay terrain, artwork and labels from it**. A painted creek does not create a movement penalty. A painted bridge does not open a crossing. A printed town name does not create or correctly name a victory point.

Before rebuilding a whole map, prove a small test containing plain ground, woods, a passable creek, a road crossing, a river, an intact/destroyed bridge, a railway and one named objective. Load it in the game, move real units, save and reload. Fix that specimen first.

This guide reports source inspection, inert native-save audits, developer documentation and a small native property-refresh fixture. It does **not** certify the current Atlanta release, resolve every historical location, or claim a new live playtest.

The game assembly inspected on this date has SHA-256 `aef8b79cb3581e489335e14831757269dc69b18ea5a66089e17ac1801a31a32d`. Match current references before compiling Harmony code; an old SDK or a version label alone is insufficient.

## 1. Know which Atlanta map you are editing

There are different Atlanta pipelines in this workspace:

| Pipeline | Identifying evidence | Consequence |
|---|---|---|
| Operational campaign-return map | `atlanta-waterways-repair/`, `atlanta-visual-upgrade/`; native 120×67 board, 8,040 cells | Its documented water-width abstraction is at 2,000 yards/hex. Its painter, crossing plates and north-up runtime are specific to that board. |
| Individual tactical battles | `hex-of-steel-civil-war/atlanta-campaign/`; stages such as Ezra Church, Rocky Face and Resaca | The handoff targets 125-yard battles, stage-specific dimensions, transformed source coordinates and the native map-overlay layer. Do not copy operational raster offsets or creek costs blindly. |

Record the exact branch/commit, scenario filename, file hash, source window, dimensions, yards/hex, turn duration, factions and active Harmony modules. Local stage sources are not necessarily committed to the same GitHub branch as the operational releases. Never report a staging proof as the installed game.

The inspected waterways staging save contains 248 `River` cells, ten bridge cells, 211 rail cells and 14 objectives. These are **that staging file's counts**, not a template for all Atlanta maps. Its status document explicitly says the repair is unfinished and has not passed live transit tests.

## 2. Use the game as the visual reference

Study the actual game with tile information displayed, then compare normal play zoom, close zoom and the overview. Useful references are the installed `StreamingAssets/Manual.pdf` and the developer's [Steam screenshots](https://store.steampowered.com/app/1240630/Hex_of_Steel/). Manual pages 5 and 33 were visually inspected for this guide: objective flags/labels remain distinct from settlement art; river and bridge interaction is shown on the native hex board.

Translate that visual grammar into Civil War art: a coherent ground surface, readable woodland and relief, clearly separated roads/rails, visible crossing structures, legible location labels and space for counters. Terrain should remain understandable with units hidden and with units present. Check grayscale and normal zoom, not only a large source image.

Use different conventions for:

- **Creek:** a narrow blue channel with restrained bank/shadow detail, leaving the surrounding land recognizable.
- **Major river:** a clearly stronger water feature with credible banks and explicit crossing structures. Its drawing can be an abstraction; neither literal geographic width nor an automatic whole-hex flood is universally correct.
- **Road:** a continuous, relatively light earth-colored route.
- **Rail:** a distinct darker line with ties/sleepers; separate parallel roads so both remain readable.
- **Works:** readable parapet/ditch symbols following the authored defensive line, without implying an impassable cliff.

The old operational Resaca repair proof visibly places the text “Resaca” over the blue channel and shows transport strokes ending at the banks without a visible spanning deck. That is an **art-proof finding**, not evidence of a broken live bridge. It illustrates why the final crossing plate, settlement, native flag and name must be inspected together.

Do not use an AI-generated complete battlefield as the geographic authority. Generative texture work can supply background material; rivers, routes, towns, works and text need deterministic placement from verified data.

## 3. Creek mechanics: passable land with a real, persistent penalty

### The important engine distinction

`Tile.Name` identifies a terrain definition/art key. `Tile.Type` and `FilterType` participate in game classification. `MPCost` is the terrain's movement-cost input. `Bridge`, `Railroad`, destruction state and unit capabilities are separate inputs. Renaming a `River` tile to “Creek” does not make it ordinary passable land.

Use a land-based creek profile when the intended effect is “crossable, but slower.” Start with the corresponding land profile and preserve its relevant properties; add the chosen movement penalty. Preserve woods/ridge effects where the creek runs through those terrains. Give each persistent combination a distinct registered name, such as `ACW Creek Meadow` or `ACW Creek Woodland`, and matching artwork where required.

Illustrative design, **not a universal game balance rule**:

| Feature | Native representation to prove | Visual treatment |
|---|---|---|
| Small creek through meadow | Land profile; meadow base MP plus a tested increment | Thin channel over meadow |
| Creek through woods | Appropriate wooded land profile plus tested increment | Channel through woodland, not a treeless water strip |
| Established road/ford crossing | Explicit chosen road/ford policy, tested with the relevant units | Visible crossing aligned with the real route |
| Unbridged major river | Native river behavior under the scenario's actual unit and weather rules | Strong water barrier vocabulary |
| Permanent bridge | Native bridge attributes and approaches; separate intact/destroyed states | Deck joins both correct banks |

The current tactical `StageCompiler/Program.cs:229–238` already attempts a creek abstraction: +1 MP on `creek=1` land cells, excluding road cells and `class=water`. That is a **local tuning choice**. It is not evidence that every historical creek was fordable, that every road crossed without delay, or that the penalty survives a native refresh.

That destination-hex surcharge also applies to travel along creek hexes. Check affordability against the actual unit's MP budget: land classification alone does not guarantee the intended unit can cross. Increasing nonrail `MPCost` can also increase the stock supply penalty; the inspected native rail branch returns zero before reading MP. Active supply modules can change the final result, so test logistics separately.

### A verified persistence trap

The installed game's `Utils.UpdateTileProperties` copies template `Type`, `FilterType`, `MPCost`, bridge and rail attributes into a tile. A safe fixture using newly constructed native Tile objects proved that per-cell MP3 becomes template MP2 for both values of the `nonDestructive` argument. A template with MP3 retains MP3. Four checks passed; no user save was deserialized or executed.

Therefore **do not rely solely on adding +1 to a serialized tile while leaving its name bound to the old MP2 profile**. Prefer a distinct CSV profile and native reference to it. An alternative Harmony reapplication needs exact scope, idempotence, verified hook timing and reload tests. The entire load caller chain was not proven here; the demonstrated reset is enough to require a persistence test.

The installed classification routine also has implementation details beyond English type names: inspection shows a Forest filter takes precedence, and Plain/Road/Bridge strings enter the PLAIN enum branch in this build. Validate the actual classification and final movement behavior instead of assuming that enum names and editor text have a one-to-one relationship.

### What to test

Use ordinary infantry, cavalry, artillery/wagons and engineers from the actual Civil War roster. Compare a control lane with an otherwise identical creek lane, with sufficient MP, no enemy ZOC and documented weather. Verify both entry directions, road crossings, woods, the next turn, and save/reload. Then introduce enemies and test AI movement and supply separately.

Do not say “River is always impassable.” Native eligibility depends on unit flags and special conditions; engineers being named/type Engineers alone is insufficient. The inspected `CanMoveOnRivers` checks amphibious/patrol-boat/pontoon/aircraft capabilities; freezing and pontoon occupancy also matter elsewhere in movement logic.

Do not implement a creek by moving the unit and subtracting MP afterward. That can let previews and AI searches underestimate the real cost or authorize an illegal route. A true **edge-crossing-only** creek toll is more exact than a creek-hex toll, but needs a verified native transition-cost hook shared by human pathfinding and AI, plus explicit decisions about supply and road exemptions. Do not invent such an API. The land-profile approach is a practical initial abstraction.

## 4. Objective names must describe the actual native objective

Maintain one feature register containing stable ID, historical name/aliases, source/date, feature kind, source coordinates, native coordinates and scenario role. Generate display labels, native names, objective-panel text and briefing references from it.

Separate:

- a geographic label such as a creek or ridge;
- a settlement footprint such as buildings around Ezra Church;
- a capturable native victory point;
- a primary/secondary victory condition;
- a reinforcement or supply location.

Do not make a creek, hill or church a VP solely to force its name to appear. VPs have game effects. The official manual distinguishes regular, secondary and major objectives; the exact scenario/rules modules determine what wins the battle. Source-game point values cannot simply be assumed to retain their original meaning in HoS.

In the current tactical pipeline:

- `data/stages/<stage>/objective-names.csv` uses `x,y,value,owner,name`. These are **source-stage** coordinates.
- `StageCompiler` prefers an authored name, then a nearby place, then an auto-name, then `Objective <value>`. It writes native `CityName` and VP flags after applying the coordinate transform.
- `Make-ObjectiveNames.ps1` generates `objective-names-auto.csv`. It is a fallback description generator, not a historical naming authority.
- `MapPainter` intentionally relies on the game's own objective labels and does not read the auto-name file for painting all those names.
- `<stage>-landmarks.csv` and `<stage>-towns.csv` serve different purposes. Keep label anchors separate from building footprints and crossing centers.

Before acceptance, export names from the **built `.sav`** and compare them with the authored register and in-game Objectives panel. Reject blanks and unexplained `Objective 50`-style names. Review duplicate names and qualify them where needed, such as `Blair's Line — North` and `Blair's Line — South`. Use a verified descriptive fallback when a historical name is unknown; do not invent a farm, bridge name or historical owner.

The compiler's “nearby place” fallback uses a coordinate-Manhattan test in the inspected source. That is not true hex distance and does not prove two features are the same place. Author important objectives explicitly. In the inspected Ezra register, `Battle Hill`, `Ezra Church` and `County Poor House` are explicit entries; retain the source evidence and check their actual native positions.

A bridge objective may legitimately sit on a water crossing. A settlement label should still indicate the correct settlement. Do not move a gameplay objective merely to make a text label look nicer; offset the label with an anchor/leader if necessary.

## 5. Lock geometry before decoration

Keep source pixels, geographic coordinates, source hexes, native offset hexes, Unity world coordinates and overlay pixels distinct. Store conversions in one tested module. North-up is a display convention, not permission to rotate only the background.

For the inspected tactical compiler, the source-row transform is parity-dependent:

```text
native_x = source_x
native_y = rows - 1 - source_y   when source_x is even
native_y = rows - source_y       when source_x is odd
native row count = source rows + 1
```

This is a **specific compiler transform**, not a general HoS import formula. The native world layout inspected in this project uses approximately `world_x = x * 4.41672956`, `world_y = 5.1 * (y + (x even ? 0.5 : 0))`. Reconfirm exact constants in the target build. The overlay's origin, pivot, scale, opacity and source-row flip must agree with the compiler. A simple vertical image flip misses column parity.

Use distributed control points: corners, center, a town, a junction and a bridge. Test even and odd columns. Record held-out error in fractions of a hex; a target below one-quarter hex is a proposed project acceptance budget, not a documented engine limit. Fail a bridge/label that visibly lands on the wrong cell even if average error is small.

Do not silently fill missing source cells with meadow. The inspected compiler has a meadow fallback; completeness must be checked before compilation. An earlier Rocky Face audit found 497 missing eastern cells from a source-window mismatch. Use coverage reports, not an attractive crop, to establish that the whole map is present.

Generate roads, rails and creek branches as explicit connected graphs with shared boundary sockets. Do not connect every neighboring flagged hex automatically: that creates false triangles, junctions and tributaries. Preserve intentional junction degree and continuity across atlas pages/bands.

## 6. Native paths, painted paths and historical paths must agree

A painted road and a native road-cost route are different things. A rail-looking stroke without the native rail state is a false affordance. Conversely, an unpainted native road leaves a playable shortcut invisible.

The older operational audit found Woodland Road links omitted by a literal `Name == 'GOG Road'` filter, and an authored Cartersville rail stroke through a native non-rail water cell. Use semantic attributes and actual registered route edges. Do not treat every touching road/rail cell as a historically intended extra branch; the engine's available topology and the cartographic centerline are related but distinct.

The inspected tactical `MakeTile` copies several CSV fields but does **not** set `Railroad`; painting the terrain source's `rail=1` cannot substitute for assigning and reading back the native flag. Check downstream modules before changing that behavior, and prove the final result with actual unit/transport tests.

Align crossing artwork with the actual native crossing cell and its approach vectors. Keep intact, destroyed, repaired, road-only and rail-cut states consistent. A pontoon crossing must not silently restore a demolished railway. Rebuild settlement/bridge overlays too; stale plates can paint old dry land or intact decks over corrected water.

Ridges should read as continuous terrain, not a mountain icon on every elevated cell. Preserve traversable gaps. Creek channels should follow plausible drainage and join their receivers; flag uphill-looking courses for source review. Modern elevation data helps with shape but does not establish 1864 roads, reservoirs, vegetation or urban extent.

## 7. Tools Claude can use

| Tool | Use it for | Important boundary |
|---|---|---|
| HoS Map/Scenario Editor | Author a small known-good fixture; inspect native names, flags, tile info, objective behavior and routes | Select/apply the correct mod; test the saved result, not only the editor view. |
| HoS Tiles Editor and Units Editor | Define persistent terrain profiles and actual movement capabilities | The developer says to create/activate the mod and select it inside the editor before saving. [Developer instructions](https://steamcommunity.com/app/1240630/discussions/0/4522261847578295157/) |
| `StreamingAssets/Modding/Tile template.png` | Measure artwork dimensions, transparency and native footprint | Inspected template is 2000×2000 RGBA; do not confuse it with 112/132-pixel internal atlas cuts or assume every asset shares a format. |
| [QGIS Georeferencer](https://docs.qgis.org/3.44/en/docs/user_manual/working_with_raster/georeferencer.html) | Register scans, retain control points, trace period routes/waterways, inspect coordinate systems | Record CRS and residuals; source label pixels are not feature-center coordinates. |
| [GDAL warp](https://gdal.org/en/stable/programs/gdalwarp.html), [rasterize](https://gdal.org/en/stable/programs/gdal_rasterize.html), Rasterio, pyproj, Shapely | Reproject, clip, sample and convert traced features into repeatable map layers | Work in an appropriate projected CRS for distances. Preserve source provenance. |
| Pillow / NumPy / SciPy; Inkscape or a layer-based raster editor | Deterministic art, masks, linework, labels, contact sheets and seams | Pretty pixels are not a terrain implementation. Keep text and geographic linework deterministic. |
| .NET SDK + official Harmony example + installed game references; ILSpy/read-only reflection | Verify native signatures, inspect costs/classification and implement scoped extensions | This is a compiled game mod, not an editable Unity project. Do not assume generic Unity Tilemap APIs apply. [Official example](https://github.com/acorsicanfrog/Example-Mod-Harmony) |
| Inert NRBF reader and the audit tool below | Read native terrain/objective fields without executing .NET save types | A `.sav`, or even `Official tiles.txt`, may be binary. Do not edit it as text or deserialize arbitrary user saves with BinaryFormatter. |
| Native game screenshots + `Player.log` | Verify final presentation, actual loaded mod hooks and acceptance outcomes | Record active mod order and scenario; logs alone do not prove correct map rendering. |

For historical sources, start with the Library of Congress [1864 campaign map](https://www.loc.gov/item/80691162/) and [Atlanta siege map](https://www.loc.gov/item/2002621283/), then verify the sheet/date relevant to each battle. [USGS topoView](https://www.usgs.gov/tools/topoview) and [elevation access](https://www.usgs.gov/the-national-map-data-delivery/topographic-map-access-points) help registration and relief; later topographic maps and modern hydrography require historical correction.

### Existing project tools to reuse carefully

Paths below are relative to the shared workspace, not guaranteed paths on every repository branch.

| Existing file/tool | What it contributes |
|---|---|
| `hex-of-steel-civil-war/atlanta-campaign/tools/Get-TerrainCoverage.ps1` and `Test-TerrainInput.ps1` | Source window coverage and input validation. Coverage does not certify classification. |
| `.../tools/Make-ObjectiveNames.ps1`, `Make-Towns.ps1`, `Fix-PlaceNames.ps1` | Naming and built-up-area tables. Review generated/fixed locations and radius-based town footprints. |
| `.../tools/Check-Terrain.ps1` and `Fix-Bridges.ps1` | Terrain findings and crossing candidates. Use review/dry-run modes first; do not automatically accept inferred bridges or run `-Fill`/`-Apply` as an audit. |
| `.../tools/StageCompiler/Program.cs` | Native scenario construction, transforms, objectives and current creek-cost attempt. Fix/verify the refresh and rail issues described above. |
| `.../tools/MapPainter/Program.cs` and `Paint-Stages.ps1` | Tactical overlays. Prefer an explicit variant: the wrapper chooses a first variant and can paint works unsuitable for another opening. |
| `atlanta-visual-upgrade/audit/extract_native_map.py` and `tools/export_routes.py` | Native terrain/route graph and art alignment audits. They have operational-map-specific paths/dimensions; parameterize before reuse. |
| `atlanta-waterways-repair/source/atlanta/waterways/geometry.py` and `test_geometry.py` | Joined water sockets and rounded transport paths. Wide-water assumptions suit that repair, not every creek. |
| `.../river_art.py` and `finish-render.py` | Water masking, bridge-plate separation, render hashes and honest source proofs. |
| `.../NativePontoonCheck.cs` and `build-native-check.py` | Native roster/capability checks. Passing fixtures do not prove UI deployment or crossing in a live game. |

### New read-only audit tool supplied with this guide

`docs/hos-map-guide-tools/audit_hos_map.py`, with its accompanying `nrbf.py`, accepts an explicit map path and optional terrain CSV. It exports native coordinates and attributes to `terrain.csv`, all VPs to `objectives.csv`, template differences to `profile-differences.csv`, and counts/review flags to `audit.json`. It does not overwrite the input save and does not execute saved game types.

```powershell
python .\docs\hos-map-guide-tools\audit_hos_map.py `
  "PATH\battle.sav" --tiles-csv "PATH\CSV\Tiles.csv" --out ".\build\map-audit"
```

Template mismatches are review findings, not automatic proof of defects: per-cell rail or cover state may be intentional or reapplied by a runtime. Missing profiles may be supplied by stock data or another active mod. Record the complete active configuration. The audit does not validate historical positions, final rendering, pathfinding, AI or supply.

Example tactical build commands, from `hex-of-steel-civil-war/atlanta-campaign`, after assigning the actual paths:

```powershell
dotnet run --project .\tools\MapPainter -c Release -- $stage $variant $out 8192
# Painter writes <stage>-overlay.json into $stage and the JPG into $out.
$env:GOG_OVERLAY_DIR = $out
dotnet run --project .\tools\StageCompiler -c Release -- `
  $managed $stage $variant $out Confederate $tiles
```

Use staging outputs first. A successful build is not permission to install into an open game. Measure target texture support and memory; 8192 is the existing painter's cap, not a promise every machine can load every resulting image. Keep a native fallback and page/band large atlases where the verified renderer supports that.

## 8. Acceptance before a map is called ready

1. **Data:** complete source window; unique stable IDs; explicit historical/source uncertainty; correct scale/orientation; all expected objects and profiles present.
2. **Native read-back:** names, MP costs, land/water classification, bridge/rail flags, ownership and objective roles match the register. Review profile differences.
3. **Geometry:** even/odd columns, corners, interior controls, page seams, road/rail junctions and bridge endpoints align. No source texture appears shifted relative to native cells.
4. **Movement:** ordinary units can cross intended creeks with the tested cost, cannot bypass intended barriers, can use valid crossings and lose access when the required crossing is removed. Test each relevant movement class.
5. **Supply and AI:** both sides can reach intended objectives and receive intended supplies; no newly trapped reinforcement, spurious rail supply corridor or creek wall. Observe at least one AI turn involving the changed feature.
6. **Objectives:** authored name, native `CityName`, map label, flag and Objectives-panel entry agree; capture affects the intended condition. Geographic labels remain distinct from VPs.
7. **State changes:** next turn, save/reload, bridge destruction/repair and rail cuts preserve both rules and matching art. Hide/show units and NATO mode must not leak hidden information or corrupt labels.
8. **Presentation:** actual game screenshots at normal, close and overview zoom, including units/flags, plus a source proof and diagnostic native grid. Do not use a source proof as the live screenshot.
9. **Release:** exact map/CSV/DLL/art hashes, compatible game version, mod load order, backup/rollback receipt and an explicit list of untested cases.

Stop at a failed prerequisite. Do not regenerate a larger, more decorative atlas to conceal an unresolved classification, registration or movement defect.

## Evidence record

- Installed official manual: `Hex of Steel_Data/StreamingAssets/Manual.pdf`, dated 19 June 2026 in the inspected copy; pages 5 and 33 visually reviewed, page 8 checked for tile information.
- Current staged operational audit: `docs/hos-map-guide-research/atlanta-native-audit/audit.json`; source SHA-256 recorded there. The save's 14 VP names are nonblank/non-generic; this does not establish that tactical or painted names are correct.
- Native movement/copy findings and limits: `docs/hos-map-guide-research/creek-contract-findings.md`, `native-mp-refresh-check.txt`, `NativeCreekRefreshCheck.cs` and `tile-refresh-native-il.txt`.
- Older, explicitly version-bound route evidence: `atlanta-visual-upgrade/audit/topology-findings.txt`.
- Tactical source: `hex-of-steel-civil-war/atlanta-campaign/HANDOFF.md`, `TERRAIN-COVERAGE.md`, `tools/StageCompiler/Program.cs`, `tools/MapPainter/Program.cs` and stage tables.

No map, mod, save or gameplay setting was changed while preparing this guide.
