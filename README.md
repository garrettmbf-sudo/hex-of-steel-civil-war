# A Nation Asunder for Hex of Steel
## Chickamauga native scenario preview 0.4

This is a native PC mod and scenario preview, not a browser game. The two included .sav files are generated from fresh Hex of Steel SDK objects, not edited third-party saves. Play either the Army of the Cumberland or the Army of Tennessee against the other as configured for the preview.

**Launch status:** verified with the developer's SDK and an independent native save reader. Not yet opened or played through in the Steam/Unity game client. Treat this build as a development preview, not a finished battle.

### Install

1. Download the ZIP under `dist/` and extract it. In Hex of Steel open the local MODS directory from the mods menu.
2. Copy the full `A-Nation-Asunder` folder there (back up and replace any installed earlier preview). Enable it without other Civil War gameplay mods for the first test.
3. Look under custom scenarios for **ANA - Chickamauga 1863 - Union** or **Confederate**. If they do not appear, open the corresponding native map in Scenario Editor, then publish/save it as a local scenario. Record errors rather than replacing an original map.
4. Do the first run without any Harmony DLL. Stock Move or Attack is used for our field batteries. The optional era guard can be installed later by copying only its DLL into the mod's `Libraries` folder and enabling the developer’s [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535) if needed.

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
- **Road speed no longer strips all cover from woods.** There are 28 wooded-road hexes with reduced cover retained and 153 high-ground tiles modeled through native Hill cost and cover rather than only overlay color. The elevation-based LOS calculation is not included in this build.
- **Headquarters have a defined support role.** The 22 HQs are non-capturing, unarmed and configured with the engine's two-hex commander range for infantry. The native UI display, bonus resolution and AI still need a live test.
- **Checked the stock river eligibility rule.** The developer's SDK denied ordinary river entry to every field formation and scheduled arrival. The three bridge tiles and native hex adjacency were checked separately. This confirms the unit restriction, not all bridge routing behavior or AI crossing choices in Unity.

### What is in the scenario

Both variants have 56 starting brigades and batteries, 22 distinct on-map division HQs, 19 scheduled arrival events and 11 objectives. The native board is 35 × 30, containing all 1,015 source hexes of the 450-yard map plus boundary padding. North is rotated to fit the native staggering convention. The engine's own neighbor generator confirmed all 5,836 directed source links without a mismatch. The independent read-back verified placements, ownership, side selection, victory-point flags and event coordinates. The native event template checks accepted all 19 arrivals per variant.

The preview uses an 18-turn limit and abstract turn times; it does not represent each Chickamauga hour. The river is drawn as river hexes, rather than the source game's hex-side waterways. Three bridge markers are registered; one brigade moves one same-bank hex to avoid a river-tile opening placement. Whether the game permits additional river movement, whether bridge control matters as intended, and whether the game executes the event schedule correctly are still **live-client tests**, not claims established by serialization. Elevation data is preserved in the build files; ridge/woods line of sight, separate limbering, multi-battle campaign persistence, an enduring fatigue ledger, and a depot economy are not implemented by the native preview.

### Rebuild and provenance

- `tools/Data/Chickamauga.json`: portable scenario spec, derived from our earlier Chickamauga prototype; openings and strengths are modeled.
- `tools/NativeCompiler/`: takes the local authoring SDK directory, and the root of this repo, then builds the two native maps. It only creates saves from its own data; it does not deserialize a Workshop save. Run `dotnet run --project tools/NativeCompiler -- PATH_TO_SDK_LIBRARIES PATH_TO_MOD_REPO`.
- `tools/verify-native.py`: independent read-back of the generated files (Python dependency: nrbf 0.1.2). `SDK_CHECKS.txt` and `Verification.json` record test results.
- `A-Nation-Asunder/CSV/`: 111 native unit entries and two original faction definitions. Artwork and optional Harmony DLL are in the downloadable ZIP. No developer SDK DLLs are shipped.
- `Optional-Harmony/source/`: optional faction-scoped modernization guard and Field Rules prototype, compiled on .NET Framework 4.8 in the ZIP; not required for the scenario.
- Technical baseline: [developer's Harmony example and SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190). Related Workshop references: [Bakinbardi's American Civil War](https://steamcommunity.com/sharedfiles/filedetails/?id=3773041458), [CivilWarUnits](https://steamcommunity.com/sharedfiles/filedetails/?id=3839174950), and [CivilWarMaps_JColeman](https://steamcommunity.com/sharedfiles/filedetails/?id=3848126091). No Workshop files are bundled.
