# Atlanta 1864 · The Resaca Crossings (0.6.7)

**After installing this core:** [Bridge Trains 0.6.8](BRIDGE-TRAINS-0.6.8.md) adds supply-gated engineering, the Calhoun breakout, and separate pontoon artwork. Existing 0.6.7 saves can use it.

[Core update](../dist/Atlanta%201864%20-%20Resaca%200.6.7%20Core%20Update.zip) · [Dalton and Rocky Face detail](../ground/resaca-proof/Dalton%20-%20Rocky%20Face%20and%20depot.jpg) · [Resaca detail](../ground/resaca-proof/Resaca%20-%20two%20crossings.jpg)

## Install

1. Close Hex of Steel and start from the full **0.6.6** Atlanta mod. Merge **Core Update** into its Mods directory. Start a **new** Union or Confederate Atlanta campaign. Existing saves retain the old crossing topology.
2. For the new artwork, extract **all four** Atlas parts into that same Mods directory. They replace the corresponding files in the existing `The-Gates-of-Georgia-Ground` add-on. Enable it alongside Atlanta and HarmonyCore. The new loader refuses old boards rather than painting a bridge that doesn't exist. Desktop DXT5 and an 8,192-pixel texture limit are required; the native terrain remains playable without the art add-on.
3. Use [Atlas part 1](../dist/Atlanta%201864%20-%20Resaca%20Atlas%201%20of%204.zip), [part 2](../dist/Atlanta%201864%20-%20Resaca%20Atlas%202%20of%204.zip), [part 3](../dist/Atlanta%201864%20-%20Resaca%20Atlas%203%20of%204.zip), and [part 4](../dist/Atlanta%201864%20-%20Resaca%20Atlas%204%20of%204.zip).

## What changed

- Dalton and Resaca now look like different railroad settlements. Dalton has the larger depot cluster; Resaca has a small north-bank hamlet with original oblique depot, store and residence artwork. Individual footprints are illustrative, not a reconstruction of every 1864 building.
- For roads and rail, the new painter guides each crossing of a hex edge toward the mapped line. It no longer curves every track through every hex center. Rail has sleepers and twin rails, wagon roads have clay surfaces and timber decks, and the two are drawn independently at Resaca. Continuous relief comes from USGS 3DEP, with north Georgia detail added for Rocky Face, the passes and neighboring ridges. Woods and hills still use the actual native movement and defense values. The new source is 7,763 × 11,785; each native tile gets 132 pixels instead of 112. Proofs are crops of the packaged art, not Steam screenshots.
- At Resaca the two original spans are separately destructible. The wagon deck still carries ground units when the W&A bridge is cut; it never feeds a through rail route. On a 2,000-yard grid the spans are deliberately separated into independently playable cells; their exact historic separation was smaller. Resaca remains a depot north of the river.
- Lay’s Ferry starts closed. A named engineer can reach the worksite and use the native bridge action; no automatic date opens it and it is not a rail link. The game represents construction as repair of a missing deck. Harmony's western-wing planner can prefer a known usable ferry when the Resaca position is defended or the rail bridge has failed. It can use the wagon fallback if the rail span is cut and the approaches are not defended. Native combat handles contact; Atlanta is still the strategic objective. Camp Creek and the north ridge offer two additional buildable fieldworks. No historical assault, withdrawal, or bridge burning is forced.

## Evidence

[Native crossing checks](Resaca-Checks.txt) read both compiler-authored scenarios, rebuild the native neighbor graph, and compare paths. The local bank-to-bank path costs 4 base MP with either span intact; closing both raises that route to 138 MP. Opening Lay’s Ferry cuts the detour to 22 MP. These are graph costs, not predicted marches under enemy control. The 27 checks cover the separate spans, construction gate, rail isolation, and AI choices. Another 30 checks exercise fieldworks. [Registered art checks](../ground/RESACA-ART-CHECKS.txt) verify coverage and source continuity. No Windows Steam run, live AI outcome, or GPU frame rate is claimed.

Historical controls: [Western & Atlantic map of Resaca and vicinity, Library of Congress](https://www.loc.gov/item/99447340/); [Town of Resaca battle account](https://www.resacaga.org/government/the-battle-of-resaca/); [National Register battlefield documentation](https://npgallery.nps.gov/GetAsset/11c94ec4-a6bb-4ca3-b3f2-eb4f0297db4e#page=16). User-supplied screenshots guided the illustrative treatment; no WDS art is included.

## Build

Run the native preparation and compiler as in the 0.6.6 notes. The painter is `atlanta/ground/paint.py` with the new `diorama.py`. Pass the pinned regional TIFF from Survey Inputs and the north TIFF from [Close Zoom Inputs](../source/Close%20Zoom%20Inputs.md); the reference painter uses JPEG quality 76. Then run `atlanta/ground/verify.py` to write the runtime layout file. Rebuild both Harmony DLLs against the pinned SDK. For the 27 crossing checks, run `dotnet run --project atlanta/arrivals/ResacaCheck -c Release -- BUILD_ROOT SDK_LIBRARIES` on your own fresh compiler outputs only.
