# Chickamauga · Registered Ground add-on for 0.9.1

**Interface polish:** [Roadbook](ROADBOOK.md) adds route costs, registered places and roads to the Terrain Lens interface.
**New optional art: [Diorama Ground](DIORAMA-GROUND.md).** [Download HD](../dist/Chickamauga%20Diorama%20Ground%20-%20HD.zip) or [SD](../dist/Chickamauga%20Diorama%20Ground%20-%20SD.zip) for the same two native scenarios. [Angled war table](Chickamauga%20-%20Angled%20War%20Table.jpg) · [Registered play-view detail](Chickamauga%20-%20Registered%20Ground%20Detail.jpg).

This is a HarmonyCore visual update for the two local ANA Chickamauga scenarios. It is not a new battle or a counter replacement.

1. Start from the full Chickamauga 0.9.1 mod with HarmonyCore enabled. Close Hex of Steel.
2. Merge `A-Nation-Asunder` from this add-on into your existing installed mod, replacing only `Libraries/Ana.Landscape.dll`. Keep the standard landscape as fallback. The update adds the 4,713 × 4,682 continuous terrain plate. The old art was 3,142 × 3,121. This is a redraw from the same terrain source materials and registered heights, not a new topographic survey.
3. For a faint grid at actual hex edges, copy `Optional Grid/ShowHexGrid.option` to the mod's `Landscape` folder and restart. Remove that marker to go back.
4. Select a friendly unit to see the selected hex’s native terrain, base cost and protection. A restrained shadow grounds the counter without replacing its artwork. Base cost is not a route quote: movement rules, unit state and enemy control are still applied by Hex of Steel.
5. To roll back, restore the older `Ana.Landscape.dll` or remove the new DLL to use native tiles. No save conversion is required.

The art shows timber decks, plank seams, dark supports and short abutments on three marked approaches, using all four original crossing cells. Reed’s is represented by two registered hexes. The in-game owner and destroyed state stay native. Demolished spans use the native destroyed-bridge art instead of showing an intact painted deck. These are representative bridge drawings, not claims about exact 1863 construction. Historical context: [NPS Cultural Landscape Report](https://irma.nps.gov/DataStore/FileSource/Get/2185297?filename=CHCH_Chickamauga_Battlefield_CLR.pdf#page=49).

## Names
The native inspector uses readable display names rather than internal IDs. The two Kings and two Beattys now have distinct names. The Wood and Stewart battery slots are labeled 8th Indiana Light Battery and Eufaula Artillery. Law’s Alabama and Robertson’s Texas designations are also included. User-renamed units, saved IDs and PNGs are unchanged. The separate counter art can use `Chickamauga name reference.csv`; old names baked into existing counter faces remain until that art is updated.

Source: [Park Commission order of battle](https://dlg.usg.edu/record/dlg_zlgb_gb5001). The chart keeps representative slots identified as such and does not claim every artillery assignment has been independently established.

## Verification
The matching game SDK checks all 1,050 staggered board positions (including edge padding), bounds and hook signatures. The build materials preserve 1,015 playable cells and nine named road chains. Verification includes unit keys, movement and protection values, and the crossing paint’s centerline. The private add-on has not been exercised in Windows Steam.
