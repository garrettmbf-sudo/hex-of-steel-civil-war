# Authentic commander portrait handoff for Dotbot

Dotbot owns map, terrain and scenario development. This package supplies commander artwork and identity mappings for integration into Survey 0.5 and later builds. It contains no maps, unit statistics, reinforcement edits, DLLs or replacement terrain.

The user's map requirement is one large continuous Chickamauga–Chattanooga region, including Lookout Mountain, Missionary Ridge, Brown's Ferry, Wauhatchie, Rossville, Ringgold and the approaches, with detailed historical terrain. The current tactical board is not that combined regional map. A modern USGS relief raster was downloaded locally as a possible source; historical roads, land cover and pre-reservoir river geography still require reconciliation. Map design and compilation are left to Dotbot.

## Assets

- **36 named commander portraits** at 212×308, plus their original-size transparent cutouts.
- **22 native HQ sprites** at 1024×1024, using the existing exact country/name filenames.
- **14 missing Survey 0.5 HQ likenesses filled.** Survey 0.5 already has officer-specific art for Baird, Cheatham, Hood, Cleburne, Sheridan, Wood, Palmer and Breckinridge. Preserve those selections unless intentionally replacing them. The remaining named HQs now have source-matched faces available.
- **14 additional library leaders**, including Rosecrans, Bragg, Thomas, McCook, Crittenden, Granger, Longstreet, Polk, Hill, Buckner, Walker, Forrest, Wheeler and Minty. These are assets only, not newly deployed commanders.

`commanders.csv` and `commanders.json` give full name, faction, echelon, exact native name where one exists, source archive member and Survey 0.5 integration status. All 22 native names were checked against the 111-row Survey 0.5 roster at commit `1d1a46fef8192714771c7dbaab3ce95909c51f48`.

## Integrate without changing the visual style

For Dotbot's framed counter renderer, use `Cutouts/<country>/<full name>.png` as the portrait insert and keep the 0.5 frame, labels and native overlays. Use `Portraits/` for portrait panels or hero slots that expect 212×308. `Native HQ Sprites/Graphics/Units/` is an alternative direct graphic replacement containing 22 unframed transparent portrait sprites; merge only the desired named files, with a backup.

Do not copy all 22 unframed files over an approved counter style automatically. Do not load both the earlier alternative counter pack and Survey 0.5 counters and depend on accidental load order. The preferred integration is portrait inserts in Dotbot's existing renderer.

## Identity and authenticity notes

- Richard W. Johnson (Union) and Bushrod R. Johnson (Confederate) have distinct source files. Joseph J. Reynolds uses `mdl_USA_JJReynolds.png`, not John F. Reynolds.
- William H. T. Walker uses `mdl_CSA_WHTWalker.png`; the archive contains several different Walkers.
- Wilder's existing HQ represents a brigade of mounted infantry. The source grouping's word “Division” must not turn Wilder into a division commander or ordinary saber cavalry.
- Longstreet and Polk's wing roles belong to the September 20 organization. The extra library artwork does not establish opening deployment dates or command assignments for a campaign.
- Portraits are mapped to the supplied named source files. This proves consistent source identity labeling, not independent authentication of every painting, its uniform color, or the date depicted. No faces, ranks, medals or insignia were generated or repainted.
- Preserve original source attribution. The archive's art remains third-party material; this package asserts no new distribution license over the supplied likenesses.

## Rebuild and validation

Run `python build.py --portraits PATH_TO_PORTRAITS_ZIP --out NEW_EMPTY_OUTPUT_FOLDER` with Python 3 and Pillow. The build uses no Windows fonts and does not change the source archive. The source receipt records archive/member hashes, Pillow version and operations; `SHA256.json` binds exported files.

The handoff checks verify 36 portrait identities, 22 exact native filenames, dimensions, RGBA transparency, manifest hashes and ZIP integrity. Native game rendering and user visual acceptance are separate integration checks and are not claimed here.
