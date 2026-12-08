# The Gates of Georgia · Atlanta 1864

**Start here:** [0.6.20 Field Command](release/RELEASE-0.6.20.md), the latest Atlanta playtest. It includes Waterways, north-up and the two faction flags. [0.6.18 North-Up](release/RELEASE-0.6.18.md) is still available as the previous non-Field build; leave the retired standalone North-up Preview disabled.

**Previous core fix:** [0.6.15 rail-load repair](release/RELEASE-0.6.15.md), included in 0.6.18. Use a fresh scenario if an older save already lost the railroad flags.

**Previous playtest:** [0.6.14](release/RELEASE-0.6.14.md) keeps Union divisions from piling onto occupied Chattahoochee decks and landings.

**Previous AI update:** [Chattahoochee Plan 0.6.13](native/CHATTAHOOCHEE-PLAN-0.6.13.md), for the 0.6.12 map. Union divisions can use confirmed alternate crossings when Bolton is blocked.

**Latest map and campaign update:** [Roads to Atlanta 0.6.12](polish/CHATTACHOOCHEE-0.6.12.md). Three engineer-built Chattahoochee crossings, a new network of approaches, and a full-board registration audit. Start a new campaign to use the new map topology.

**Earlier release:** [0.6.11 release candidate](release/RELEASE-0.6.11.md). One cumulative core update replaces the individual gameplay patches, and the release page separates verified offline behavior from remaining Steam acceptance work.

**Latest gameplay update:** [Live Rail Supply 0.6.11](native/LIVE-RAIL-0.6.11.md). Depot output reacts to a rail cut on the next supply trace; road and pontoon crossings cannot replace the railroad.

**Bridgehead:** [Clear the Bridgehead 0.6.10](native/BRIDGEHEAD-0.6.10.md). Engineers make room for infantry on repaired crossings, and the Federal ferry wing keeps moving beyond the south landing.

**Engineering:** [Bridge Approaches 0.6.9](native/BRIDGE-APPROACHES-0.6.9.md). AI bridge crews stage on friendly banks with enough stores and actions to open the crossing; refused orders explain the supply problem.

**Previous gameplay update:** [Bridge Trains 0.6.8](native/BRIDGE-TRAINS-0.6.8.md) requires a live supply trace for bridge work and gives the ferry approach a south-bank exit.

**Terrain and map:** [Resaca Crossings and Atlas 0.6.7](native/RESACA-0.6.7.md). Separate road and rail spans, conditional Lay’s Ferry, two buildable defensive positions and a 132-pixel terrain redraw.

**Stage 14: native engineers.** [Download the 0.6.6 cumulative updater](dist/Atlanta%201864%20-%20Engineers%200.6.6%20Updater.zip) to apply over the [0.6.4 full build](dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip) · [Engineer controls and editor notes](native/ENGINEERS-0.6.6.md) · [Fieldwork rules and sources](native/FIELDWORKS-0.6.5.md) · [Replacement rules and installation](native/REPLACEMENTS-0.6.4.md) · [Roswell ford and sources](native/ROSWELL-0.6.3.md) · [Crossing-aware Union AI](arrivals/ROUTES-TO-ATLANTA.md) · [Mounted roles and sightline rules](native/OBSERVATION-0.6.2.md) · [Opening defenses and sources](native/DALTON-0.6.1.md) · [Terrain changes and sources](native/TERRAIN-0.6.md) · [Economy and reinforcement audit](native/AUDIT-0.5.2.md) · [Campaign result and deadline fix](arrivals/CAMPAIGN-RETURN.md) · [Operations and AI notes](arrivals/OPERATIONS.md) · [Rail supply and eastern route](arrivals/RAIL-SUPPLY.md) · [Reinforcement rules and provenance](arrivals/README.md) · [Install and offline verification](native/README.md) · [Implementation and release plan](DEVELOPMENT_PLAN.md). This contains two native May 7 scenarios with conditional arrivals, rail-fed depots, optional AI objectives and a final campaign return, not a finished or balanced campaign. The map survey below remains the geographic reference.

## Optional counter and terrain packs

**New northern terrain playtest:** [Illustrated Dalton–Resaca overlay 0.6.17](art/illustrated-north/README.md). Install over Ridges and Towns 0.6.16. Existing campaigns can use the new art without a restart.

**Optional painted terrain:** [Ridges and Towns Atlas 0.6.16](art/ridges-and-towns/README.md) replaces the earlier atlas installers. It repaints six towns and the main Dalton–Resaca ridges without moving the board or its routes.

[Command and formation counters](counters/README.md): 45 matching chits with archival headquarters portraits and optional upright rendering. They are part of the full build.

[Painted Ground add-on](ground/README.md): continuous terrain built for the installed Atlanta scenarios. The art add-on does not change movement or saved state; the native terrain inspector shows the effective rules.

## Registered theater

Chattanooga to Lovejoy’s Station: 8,040 north-up hexes, 2,000 yards (1,828.8 m) between centers, UTM Zone 16N. May 7–September 18 is a 135-day design horizon, not a historical fall date. The city label and adjoining railroad junction occupy separate adjacent cells; the railroad routes actually meet at the junction.

This pass distinguishes **documented corridors** from exact traces. Ten period road corridors include the three Dalton approaches, the western route via Etowah crossings and Stilesboro, and old Pace’s Ferry Road. Their endpoints and important control points are documented; intermediate bends are operational reconstructions where there is no precise alignment. These are not all the roads in the theater.

- **Mill Creek Gap:** railway and wagon road use the notch west of Dalton. The 1864 flooding was deliberate, not a natural permanent lake.
- **Dug Gap:** an ascending ridge crossing southwest of Dalton, not another valley floor.
- **Snake Creek Gap:** separate from Dug Gap, northwest of Resaca. Its road turns south through the gap and then east toward Resaca, rather than cutting directly over the ridge.
- **Allatoona:** restored the original W&A alignment through the pass and relocated the railroad’s Etowah crossing to the surviving stone piers. The replacement near the reservoir is not used as a campaign route. The substituted alignment comes from the georeferenced [1890 Cartersville](https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/HistoricalTopo/PDF/GA/125000/GA_Cartersville_467618_1890_125000_geo.pdf) and [1909 Acworth](https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/HistoricalTopo/PDF/GA/62500/GA_Acworth_467577_1909_62500_geo.pdf) USGS sheets, prior to the relocation, tied to the cut and bridge.

The atlas registers nine crossing sites with separate types. Resaca, Etowah and Bolton are railroad bridges; Milam’s and Gillem’s are wagon bridges. Island Ford remains conditional. Roswell Shallow Ford is playable in 0.6.3 under the assumption of passable water levels. Lay’s and Pace’s are ferry/pontoon sites, not standing bridges available to armies on May 7. Bolton is a modern-alignment proxy for the correct historical crossing reach, not a surveyed 1864 deck. Its nearby wagon bridge and Power’s/Isom’s ferries are documented but not yet assigned usable edges. The Lay’s Ferry point marks the vicinity of the Snake Creek mouth, not surveyed ferry landings.

For rules work, use **[registered-corridors.json](geography/registered-corridors.json)**. It includes the corrected rail, road, gate and regular river-edge layers. The older `registered-theater.json` retains the modern survey inputs, including uncorrected rail, for comparison; **do not use its rail layer for movement**. The native preview preserves the stock engine. Its single Etowah approach-cell adjustment prevents a passable flank edge near the railroad bridge; see the native verification notes. The route-graph check rejects extra water crossings introduced by snapping a meandering river to hex centers, and verifies that removing any of the three authorized railroad bridges breaks the through line.

## Terrain and close zoom

- [Dalton and Rocky Face](previews/Atlanta%20-%20Dalton%20and%20Rocky%20Face%20close.jpg), [Snake Creek and Resaca](previews/Atlanta%20-%20Snake%20Creek%20and%20Resaca%20close.jpg), [Etowah and Allatoona](previews/Atlanta%20-%20Etowah%20and%20Allatoona%20close.jpg), and [Chattahoochee and Atlanta](previews/Atlanta%20-%20Chattahoochee%20and%20Atlanta%20close.jpg) are **original-size map renders**, not enlarged overviews or in-game screenshots. They draw about 122–152 pixels per hex and use approximately 26–31 m regional USGS relief inputs where available. Look at the files at 100%. The overview remains a separate rendering scale.
- All 8,040 cells carry center elevation and the range of seven within-hex elevation samples, with source resolution. Slope and elevation are measured, not painted onto arbitrary hexes. These summaries won't capture narrow cuts, individual banks or small ravines.
- The modern DEM still includes reservoir-surface elevations and altered ground near Lake Allatoona. The pre-dam rail is restored, but **pre-dam valley relief and submerged stream courses are not yet reconstructed**. In other areas tree cover, fields and minor roads remain interpretive until district-by-district evidence permits more. Do not read a depicted forest as a surveyed 1864 stand.
- The period U.S. Chief of Engineers sheets, wartime Resaca field sketch, NPS accounts and Georgia Historical Society marker sources are indexed in [period-corridors.json](geography/period-corridors.json). Artwork uses the team’s own continuous Chickamauga materials, not publisher artwork.

## Reproduce and verify

Unzip [the regional survey inputs](source/Atlanta%20-%20Survey%20Inputs.zip) into a working directory. See [close-zoom elevation requests](source/Close%20Zoom%20Inputs.md). With Python, NumPy, SciPy, Pillow and pyproj, run from the repository root:

```sh
python atlanta/geography/register.py INPUTS atlanta/geography
python atlanta/geography/register-corridors.py atlanta/geography/registered-theater.json atlanta/geography/registered-corridors.json INPUTS/atlanta-3dep.tif INPUTS/detail/north.tif INPUTS/detail/mid.tif INPUTS/detail/south.tif
python atlanta/atlas/paint-detail.py atlanta/geography/registered-theater.json atlanta/geography/registered-corridors.json tools/Art/Painted-Atlas-Source.png atlanta/previews INPUTS/atlanta-3dep.tif INPUTS/detail/north.tif INPUTS/detail/mid.tif INPUTS/detail/south.tif
python atlanta/atlas/paint-survey.py atlanta/geography/registered-theater.json INPUTS/atlanta-3dep.tif tools/Art/Painted-Atlas-Source.png atlanta/previews --corridors atlanta/geography/registered-corridors.json
python atlanta/tests/verify-geography.py
python atlanta/tests/verify-corridors.py
```

Next development gate: extend the geographic survey and period artwork, broaden late-campaign coverage, and improve sustained opposition. Native scenarios have passed offline checks; no Steam playthrough has been performed.
