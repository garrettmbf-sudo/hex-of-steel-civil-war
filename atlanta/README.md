# The Gates of Georgia · Atlanta 1864

**Stage 1: registered theatre survey. This is not a playable Hex of Steel scenario.**

**Development directive:** [Implementation and release plan](DEVELOPMENT_PLAN.md) — agreed engine-first scope, map/art requirements, logistics and AI feasibility gates, and acceptance tests for Dotbot. This plan does not change the survey's current playable status.


A north-up map from Chattanooga to Lovejoy’s Station, with room to leave the Western & Atlantic corridor. The six-direction lattice is laid out in UTM Zone 16N with a measured 2,000-yard center-to-center spacing. It contains **8,040** hex positions, an intentional larger starting grid than Vicksburg; it needs a native performance pass before being frozen for release.

## What is actually present
- USGS 3DEP sampled heights for all cells, 33 settlement or terrain controls, and native-compatible staggered indices.
- The Western & Atlantic and Macon & Western alignments, selected from modern federal track geometry using the documented historical station sequence. The two meet at a shared Atlanta hex, and their registered cells remain contiguous. Modern segments are *alignment controls*, not a claim that each curve is survey-exact in 1864.
- Named USGS hydrography drawn as centerlines, not wide modern reservoir surfaces. Period banks, crossings and secondary roads are still to be verified. These illustrations grant no movement or supply rule.
- First original painted survey plates using the same continuous material sheet as Chickamauga. Woodland and small texture details are interpretive. The northern close-up shows the hexes so the placement of Snake Creek Gap can be checked directly.
- May 7 opening and September 18 sandbox deadline, **135** inclusive daily slots. This is a design endpoint, not a claim that Atlanta fell in September 18.

## References and provenance
- [Contemporary U.S. Coast Survey map, 1864](https://www.loc.gov/item/80691164/) and [five-sheet U.S. Chief of Engineers Atlanta Campaign atlas](https://www.loc.gov/item/2008628278/): period corridor and place controls. No publisher art or board rules are included.
- [Western & Atlantic Railroad map](https://www.loc.gov/item/98688854/): documented station sequence, not geographic geometry.
- [USGS 3DEP](https://www.usgs.gov/3d-elevation-program), [USGS National Hydrography Dataset](https://www.usgs.gov/national-hydrography/national-hydrography-dataset), and [Federal Railroad Administration GIS](https://railroads.dot.gov/rail-network-development/maps-and-data/maps-geographic-information-system/maps-geographic): modern control layers.
- The newer retained Atlanta Is Ours Forge HTML bundle and its development notes were reviewed for design lessons. The exact November 27 editable ZIP was not found. The alternate Atlanta HTML is not reused as an engine, and its maps and printed combat tables have not been republished. Its computerized tests show why capturing Atlanta alone is a bad benchmark: its adopted tuning won somewhat more often but also produced more collapsed Union armies.

## Reproduce
Unzip the source data archive into a working folder. With Python, NumPy, SciPy, Pillow and pyproj, run:
```sh
python atlanta/geography/register.py INPUTS atlanta/geography
python atlanta/tests/verify-geography.py
python atlanta/atlas/paint-survey.py atlanta/geography/registered-theater.json INPUTS/atlanta-3dep.tif tools/Art/Painted-Atlas-Source.png atlanta/previews
```
Original files are modern government data. The development inputs are pinned by hash in the archive.

## Next gate before game packaging
Register period roads and verify initially usable crossings on both banks; keep options such as Lay’s Ferry distinct from already operating bridges. Build the May 7 division roster from source, not the later Forge deployment, then compile both native sides and verify the same Chattanooga–Dalton–Resaca opening beneath them. A complete theater map is not evidence of a full campaign or a capable Sherman.
