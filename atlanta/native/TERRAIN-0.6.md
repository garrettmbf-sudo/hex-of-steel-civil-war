# Atlanta 0.6 · The ground matters

Two new starts use the existing 2,000-yard board. There is no new movement, supply or siege system.

| Ground | Stock movement points to enter | Cover rating |
|---|---:|---:|
| Field | 2 | 0% |
| Road | 1 | 0% |
| Woodland road | 1 | 12% |
| Woodland | 3 | 20% |
| Open ridge | 3 | 12% |
| Wooded ridge | 4 | 24% |
| Dug Gap | 3 | 24% |

These are scenario settings, not a universal final damage formula. Weather, morale, other modifiers and rounding can change the result. Terrain classified as Hill keeps the stock hill retaliation modifier. Rivers, bridge states, rail alignments, depots, ownership, arrivals and the deadline are unchanged. Dug Gap remains an open land route but is no longer as fast as Mill Creek Gap or Snake Creek Gap. A woodland road is still useful marching ground, without receiving all the cover of a wooded slope.

## What is historical and what is modeled

- **Historic controls:** [Dalton and vicinity, 1864](https://www.loc.gov/item/99447330/) and the [NPS landscape report](https://irma.nps.gov/DataStore/FileSource/Get/2214792?filename=KEMO+CLR+final+November+2013.pdf) distinguish the steep Dug Gap approach and place the Kennesaw ridge and wooded slopes. The Little Kennesaw–Pigeon Hill sector uses the adjacent high-relief hex instead of converting the nearby Western & Atlantic track into a mountain. [Pickett's Mill National Register description](https://npgallery.nps.gov/GetAsset/91b5345e-63c0-4ded-9dfa-0dbeb32cf3ce) records a wooded ravine. [U.S. Army campaign history](https://www.govinfo.gov/content/pkg/GOVPUB-D114-PURL-gpo55167/pdf/GOVPUB-D114-PURL-gpo55167.pdf) describes the wooded New Hope sector. These descriptions identify local features, not 2,000-yard field boundaries.
- **Regional woodland proxy:** the [USGS Annual NLCD](https://www.usgs.gov/centers/eros/science/annual-nlcd-data-access) 2023 Collection 1.1 grid, through the [Stanford-hosted copy](https://data.naturalcapitalalliance.stanford.edu/dataset/sts-e79680332381a7aca7bd2636f844e2695d6b520e8ecb74362e7f6c289c0f7150), is sampled at 60 m in the registered projection. Hexes with at least 72% of pixels in forest classes 41–43 receive woodland unless they carry rail, a depot, water or a protected crossing. Modern urban land does **not** add buildings or reduce inherited ridge relief. This is not a period reconstruction. Registered overrides are in `period-cover.json`; `sample-woodland.py` and `landcover-proxy.json` retain the sampling recipe and derived inputs.
- **No later historical trench lines were placed on the May 7 board.** Native unit entrenchment remains in force. This pass adds neither terrain-based artillery LOS nor a timetable that constructs the June and July positions regardless of events.

To reproduce the woodland lookup, use GDAL nearest-neighbor resampling (the clipped raster is not shipped):

```sh
gdalwarp -r near -te 639000 3696000 765000 3888500 -t_srs EPSG:32616 -tr 60 60 \
  /vsicurl/https://data.naturalcapitalalliance.stanford.edu/download/global/NLCD/LandCover/MRLC_Annual_NLCD_LndCov_2023_c1v1.tif cover-utm16.tif
python atlanta/native/sample-woodland.py atlanta/geography/registered-theater.json cover-utm16.tif atlanta/native/landcover-proxy.json
```

## Combat fix and installation

The pinned Hex of Steel SDK skips the regular tile-cover deduction for infantry attacking another infantry-type unit. The Harmony correction fills only that case for GOG line infantry on the new local Atlanta terrain. It does not reapply cover to artillery, change retaliation or support fire, write to the save, or override a deduction already supplied by the engine. Matching terrain keys leave older saves and other scenarios untouched. Terrain movement costs work without HarmonyCore.

Replace the `The-Gates-of-Georgia` folder in the Mods directory and start either **GOG - Atlanta 1864 - Campaign Return Preview** scenario to get the new terrain. Keep HarmonyCore enabled. The optional Painted Ground edition still recognizes both scenario names and is cosmetic; its decorative tree patches are not the terrain classification. Inspect the hex's native terrain if unsure or turn off Painted Ground to see the stock-profile tile art. Neither the new map terrain nor its revised geometry cues are written into older saved campaigns.

## Verification

The build checked both sides through the pinned official SDK and compared the serialized saves with the authored 0.5.2 archives. Both passed all 8,040 terrain checks, protected crossings, unchanged transport/depot positions and six control sites. The shared suite passed 444 checks, including cover arithmetic, arrivals, AI selection rules and the deadline. No live Hex of Steel run or human balance verdict is claimed.
