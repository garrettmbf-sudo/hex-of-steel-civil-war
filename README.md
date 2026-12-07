# A Nation Asunder for Hex of Steel

**Also available:** [Vicksburg 1863 native campaign and 450-yard assaults](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/vicksburg-native/vicksburg) on its own branch. Use the Vicksburg download separately; simultaneous activation with Chickamauga is not verified.

## Chickamauga 0.9.1 · officers and batteries

**[Download the full private 0.9.1 package](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/archive/efe3ce944be438d237602e3341c8acbe6a5da3b3.zip)** · [Upgrade an existing 0.9 install](dist/Chickamauga%200.9.1%20-%20Combat%20Update.zip) · [Rules and verification](dist/Chickamauga%200.9.1%20combat%20update.md)

Named infantry now receives a meaningful bonus from its own headquarters. Artillery support uses distance from the gun and honors native movement counters. Both changes are scoped to local Chickamauga with HarmonyCore; no new maps or saved state. The SDK and package checks passed; the combined Windows Steam client pass is still open.

## Chickamauga 0.9 · integrated PC test build

**[Download the complete test package](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/archive/f56601a85f00aa4876218dd0989df4921526b66a.zip)** · [Install and Steam checklist](dist/Chickamauga%200.9%20install.md) · [Packaging verification](dist/Chickamauga%200.9%20assembly%20checks.md)

One private download replaces seven manual downloads: two native Chickamauga scenarios with the current wagon parks, corrected Painted Atlas, period sounds and named counters, plus Field Desk, Field Rules, Landscape and Field Fire. The package offers a no-DLL fallback. The new Windows preparation script verifies all packaged files before exposing the ready mod and never writes to the game's directories. This is the first combined build; the combined Harmony setup still needs a Steam client run. Do not merge it into an older install.

The notes below preserve earlier development milestones and are not the current installation path.

## Chickamauga Painted Atlas 0.8.0 · native PC preview

**Install the Field Desk extension to see the new interface inside Hex of Steel.** This is a native mod, not a separate game or a reskin of all Hex of Steel. Steam 8.5.2 launched an older 0.4 build. This package passed authoring SDK and independent native-save checks; the new interface has not yet been inspected in Steam.

### Painted Atlas 0.8
**Use the [seam-corrected terrain packs](dist/Painted%20Atlas%200.8%20seam%20fix.md).** The paint now overlaps neighboring hex edges to prevent dark screen-space gaps at small zooms. No save reset or rules change is required if upgrading from the original 0.8 art.

- The existing 450-yard terrain is repainted with original watercolor-and-ink atlas textures. The shaded limestone slopes are selected from the registered elevation samples and the direction of change between neighboring hexes. Layered oak-and-hickory canopy, painted stubble, warm creek banks, wheel tracks and timber planks replace the previous flat terrain textures.
- The map retains the same brush-sized markers, 151 registered road/bridge hexes, three named crossings and all location and unit assignments. The creek’s defended water hexes are the original game abstraction; the artwork is not a surveyed sub-hex bank or historical field boundary map.
- The optional Field Desk uses the ANA frame without the second stock backing where the native renderer confirms it has loaded the custom sprite. It does not alter the configured unit size, health or activation indicators. The asset check tested all counter alpha bounds against the engine hex size at the larger stock default scale.
- Both map variants were checked against Field Service 0.7.1. All 1,050 native positions per variant, terrain costs and cover, ownership, all formation records, 19 arrivals and the round-18 objective compare equal. Artwork and the optional visual extension changed; no movement or elevation mechanics changed. The preview files are direct renders of the export textures, not Steam screenshots. Live verification of the exact 0.8 build remains open.
- From GitHub use all four 0.8 ZIPs together, as described in the [install note](dist/Painted%20Atlas%200.8%20install.md). Replace the old local mod folder; do not add the 0.8 tiles on top of a running older mod. Open a fresh 0.8 scenario to see the new tile variants.

Rebuild the art and package data with `bash tools/rebuild-painted-atlas.sh PATH_TO_SDK_LIBRARIES` (.NET 8, Python 3, NumPy, Pillow, and nrbf 0.1.2). Run `python tools/check-painted-equivalence.py PATH_TO_0.7.1` to repeat the independent rules audit.

### Field Service 0.7.1
- **Roads are visible and joined:** 36 directional road and bridge variants follow the nine registered routes across 151 hexes. Road artwork does not introduce direction-specific movement restrictions. This retains the 450-yard board and the correct absence of a period rail line inside this tactical footprint.
- **Crossings were also repaired in the rules.** The SDK treats a River tile as river even when its Bridge flag is set. The four crossing hexes now use the engine’s Bridge terrain and cost two movement points, including for field batteries. Unbridged water remains River. The native editor/runtime terrain class and flags passed audit; movement through the client still needs a test.
- **Every named on-map HQ has its own likeness.** The private commander handoff supplied 18 cutouts: 14 that replace generic staff art, plus Baird, Palmer, Cheatham and Breckinridge. Cleburne, Wood, Hood and Sheridan retain their earlier art. Existing metal frames and exact native unit keys are unchanged; Wilder’s banner now says Brigade Command. The handoff verifies source names, not historical uniform colors or artwork licensing.
- **Period sound bindings:** All 111 native unit definitions use matching local movement and attack files, rather than blank references. Nine original synthesized effects cover foot march, hoofbeats, gun teams, river craft and gunfire. The earlier log’s null audio warnings cannot be declared resolved until a fresh client run.
- The optional **Field Desk** now logs the number of loaded custom terrain keys and any unresolved terrain or sound assets when the benchmark scene opens. This is a local diagnostic, not a rule change. The original deadline and both side selections remain.

Run `bash tools/rebuild-field-service.sh PATH_TO_SDK_LIBRARIES` with .NET 8, Python 3, Pillow and nrbf 0.1.2 to rebuild the maps and verify the package. Optional: use `tools/import-commanders.py` with the repo handoff archive, then `tools/draw-cast-counters.py` to regenerate the HQ art.

### Field Desk: the first interface conversion
- Original engraved brass glyphs for the land toolbar and readable unit branches, including distinct mounted infantry, staff and gun symbols. Replaces the available native icons for reinforcement, ammunition, marching supply, engineering, objectives, undo, end round, and several unit readout fields. The new actions use the native click handlers.
- Hides dedicated aircraft, parachute, submarine, purchases and upgrade controls; also hides research and policy launchers when wired through the recognized native callbacks. Hides the armor/anti-air/anti-tank readouts and WWII kill categories on the native unit cards/history handled by this pass. Some icons are bound by Unity prefab structure; the extension refuses ambiguous row matches.
- Existing movement, selection, map markers, order of battle, shortcuts and save/reload remain native. The interface extension applies only to the **two installed, local Chickamauga scenarios**, not stock maps, the main menu, editor or multiplayer.
- The 18-round clock now has a **native held objective**: Rossville Road. The Union defends it; the Confederates try to take it. When both sides finish round 18, the holder wins the timed assessment. Stock all-major-objectives victory may still finish the fight earlier. The baseline SDK evaluated both ownership outcomes from both sides. Field Desk also removes the stock deadline evaluator's dependence on whose turn is active for these two scenarios only.
- Optional Field Rules remains separate; install only Field Desk first. Remaining modern menus/icons have not all been replaced. The 0.4 audio errors and current sprite rendering still need a client run.

Sources for the native implementation: [developer’s Harmony SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190) and [developer’s explanation of held objectives and turn deadlines](https://steamcommunity.com/app/1240630/discussions/0/3176733459032792153/).

### Terrain and counters retained from Survey 0.5
- **One terrain set, no unresolved art keys in the files.** Eight original summer graphics cover meadow, woods, deep woods, ridge, road, woodland road, creek and bridge. The 0.4 review and player screenshots showed black or placeholder terrain and poor woodland readability. Each emitted tile now has an exact local tile definition and matching PNG. Ridge cost and woodland-road cover remain differentiated; these graphics and elevations do not add custom line of sight.
- **Nine period-referenced road chains.** 147 dry road hexes and three named crossings (represented by four bridge hexes) are registered in both scenario files. Named alignments are generalized to the 450-yard grid. The Chattanooga-area Western & Atlantic did not cross this tactical footprint; the later intrapark railway is intentionally absent. Do not interpret the railway omission as applying to an expanded campaign map.
- **Relief from measured data.** USGS elevation was sampled at all 1,015 source hex centers. This is modern elevation, not a claim of exact 1863 land cover or grade. Contemporary historical references and the NPS cultural landscape work informed road alignment; generalized woodland/creek geometry remains modeled.
- **111 illustrated playing pieces.** Side-tinted gunmetal frames, compact formation labels and recognizable infantry, cavalry, mounted infantry, gun and staff art replace the old icons. Survey 0.5 started with eight officer-specific portraits; the 0.7 release above now covers all 22 named HQs. See [art credits](tools/Art/CREDITS.md).
- The repository previews show the exact exported route geometry and counter art. They are **not screenshots of the client**.

The [independent 0.4 live review](reviews/2026-12-06-chickamauga-0.4-live-review.md) is retained. Unresolved live tests include an unswapped Steam replay across the strengthened round-18 deadline, reported audio errors, controlled bridge/road moves, arrivals, and save/reload. The new deadline is tested through the SDK. Sound assets are bound in 0.7; no AI change is claimed.

Sources: [NPS Cultural Landscape Report](https://irma.nps.gov/DataStore/FileSource/Get/2185297?filename=CHCH_Chickamauga_Battlefield_CLR.pdf#page=48), [U.S. Army battlefield history and maps](https://www.govinfo.gov/content/pkg/GOVPUB-D114-PURL-gpo76789/pdf/GOVPUB-D114-PURL-gpo76789.pdf#page=32), [NPS railroad history](https://npshistory.com/publications/chch/adhi/chap1.htm), and [USGS 3DEP](https://elevation.nationalmap.gov/arcgis/rest/services/3DEPElevation/ImageServer).

### Install

1. Download the ZIP under `dist/` and extract it. In Hex of Steel open the local MODS directory from the mods menu.
2. Copy the full `A-Nation-Asunder` folder there (back up and replace any installed earlier preview). Enable it without other Civil War gameplay mods for the first test.
3. Look under custom scenarios for **ANA - Chickamauga 1863 - Union** or **Confederate**. If they do not appear, open the corresponding native map in Scenario Editor, then publish/save it as a local scenario. Record errors rather than replacing an original map.
4. To enable **Field Desk**, install and enable [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535), then copy **only** `Optional-Harmony/Libraries/Ana.FieldDesk.dll` into `A-Nation-Asunder/Libraries`. Start a fresh scenario from the mod. Remove this one DLL if you want the unchanged, no-Harmony interface; the native Rossville objective stays.

### Field Rules in 0.4

The no-DLL baseline now distinguishes smaller, regular, and larger infantry brigades independently of their HP. Wilder's mounted infantry move farther and have a higher close-range fire rating without being recategorized as cavalry; the [National Park Service](https://www.nps.gov/places/tourstop6lightningstrikes.htm) documents their mounted infantry role and repeating rifles. Light sections, standard batteries and Lilly’s supporting battery have different mobility, fire and ammunition limits. Values are provisional game tuning, not claims about exact issue or delivery rates.

The separately installed `Ana.FieldRules.dll` adds three prototype rules. Copy it from `Optional-Harmony/Libraries` into the mod’s `Libraries` directory with the game closed, after installing HarmonyCore. It applies only to the named ANA Chickamauga scenarios, checks three exact SDK hook signatures and unpatches its own changes if registration fails. Use the no-DLL preview if the game does not log registration.

- **Command:** A named infantry brigade without its living assigned HQ in range loses the stock general bonus. A nearby headquarters from another division does not substitute. If its assigned HQ is present, eligible and in range, the engine's standard calculation still applies. This is not a full headquarters order or delay model.
- **Exertion:** Marching two or more hexes reduces that turn's attacking infantry damage in the existing morale calculation. Counterfire and supporting fire are excluded. This is embedded in the ongoing turn, not a persistent fatigue ledger.
- **Supply locations:** In the engine's supply tracing, ordinary objective markers do not become supply depots. Rossville Road, McFarland’s Gap, Ringgold Road and Lee and Gordon’s Mills can remain supply locations when stock rules permit, and the patch does not override a closed stock line. This is not an independent wagon, ration or depot inventory model. Test with the host's Complex Supplies option where available.

The SDK checks compiled both DLLs and use the real SDK hex-distance helper to show that a nearby assigned HQ qualifies, while a distant, destroyed, unrelated or differently owned HQ does not. They also test the marching exertion formula’s thresholds and the depot eligibility function. Harmony deployment and gameplay through Unity remain unverified. For first live smoke: compare the baseline with the same saved turn using Field Rules; move the brigade away from its named HQ while leaving another nearby, compare stationary and marching attacks, and inspect resupply near Kelly Field versus a designated rear supply point.

### Refinement in 0.3

- **Strength is no longer uniform.** The checked roster and native save use the same normalized starting HP. Infantry opens at 7–12 HP in this scenario; smaller and larger field batteries have separate strength and fire values. These are game values derived from the source roster's modeled effectives, not verified muster totals.
- **Start with contested major ground.** The Union holds Rossville road and Snodgrass Hill; the Confederates hold Ringgold road entry and Jay’s Mill. In 0.2 all major objectives started with the Union. Neither side now starts in possession of all the major objectives. Seven other named objectives remain.
- **Road speed no longer strips all cover from woods.** In 0.5 there are 50 wooded-road hexes with reduced cover retained and 123 high-ground tiles modeled through native Hill cost and cover rather than only overlay color. The elevation-based LOS calculation is not included in this build.
- **Headquarters have a defined support role.** The 22 HQs are non-capturing, unarmed and configured with the engine's two-hex commander range for infantry. The native UI display, bonus resolution and AI still need a live test.
- **Checked the stock river eligibility rule.** The developer's SDK denied ordinary river entry to every field formation and scheduled arrival. The bridge tiles and native hex adjacency were checked separately. This confirms the unit restriction, not all bridge routing behavior or AI crossing choices in Unity.

### What is in the scenario

Both variants have 56 starting brigades and batteries, 22 distinct on-map division HQs, 19 scheduled arrival events and 11 objectives. The native board is 35 × 30, containing all 1,015 source hexes of the 450-yard map plus boundary padding. North is rotated to fit the native staggering convention. The engine's own neighbor generator confirmed all 5,836 directed source links without a mismatch. The independent read-back verified placements, ownership, side selection, victory-point flags and event coordinates. The native event template checks accepted all 19 arrivals per variant.

The preview uses 18 rounds and abstract turn times; it does not represent each Chickamauga hour. The river is drawn as river hexes, rather than the source game's hex-side waterways. Three named crossings are registered; one brigade moves one same-bank hex to avoid a river-tile opening placement. Whether the game permits additional river movement, whether bridge control matters as intended, and whether the game executes the event schedule correctly are still **live-client tests**, not claims established by serialization. Elevation data is preserved in the build files; ridge/woods line of sight, separate limbering, multi-battle campaign persistence, an enduring fatigue ledger, and a depot economy are not implemented by the native preview.

### Rebuild and provenance

- `tools/Data/Chickamauga.json`: portable scenario spec, derived from our earlier Chickamauga prototype; openings and strengths are modeled.
- `tools/NativeCompiler/`: takes the local authoring SDK directory, and the root of this repo, then builds the two native maps. It only creates saves from its own data; it does not deserialize a Workshop save. Run `dotnet run --project tools/NativeCompiler -- PATH_TO_SDK_LIBRARIES PATH_TO_MOD_REPO`.
- `tools/verify-native.py`: independent read-back of the generated files (Python dependency: nrbf 0.1.2). `SDK_CHECKS.txt` and `Verification.json` record test results.
- `A-Nation-Asunder/CSV/`: 111 native unit entries and two original faction definitions. Artwork and optional Harmony DLL are in the downloadable ZIP. No developer SDK DLLs are shipped.
- `Optional-Harmony/FieldDesk/`: this release’s C# interface sources and icon files; `tools/field-desk-icons.py` is the original icon generator. Build with `dotnet build -c Release -p:HosSdkReferences=PATH_TO_SDK_LIBRARIES Optional-Harmony/FieldDesk`.
- `Optional-Harmony/source/`: optional faction-scoped modernization guard and Field Rules prototype, compiled on .NET Framework 4.8 in the ZIP; not required for the scenario.
- Technical baseline: [developer's Harmony example and SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190). Related Workshop references: [Bakinbardi's American Civil War](https://steamcommunity.com/sharedfiles/filedetails/?id=3773041458), [CivilWarUnits](https://steamcommunity.com/sharedfiles/filedetails/?id=3839174950), and [CivilWarMaps_JColeman](https://steamcommunity.com/sharedfiles/filedetails/?id=3848126091). No Workshop files are bundled.
