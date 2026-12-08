# Waterways 0.6.19 · packaged playtest

Use the [0.6.19 release page](../release/RELEASE-0.6.19.md) for downloads and the fresh-start test. This checkpoint has been extended into installable core and art overlays; the stable Atlanta branch is not displaced by an untested Steam playtest.

- Native data: 45 existing unit profiles plus two purchasable engineer-built pontoon trains. The four opening engineer instances (two per scenario) now have the two missing native attributes. The byte patch round-trips to the original map exactly if those fields are reversed.
- Procurement: the native maps were shipped with `DisablePurchases=true`. The Atlanta-specific Harmony layer enables the store during the human turn in the two local Atlanta scenarios, filters the purchase catalog to that faction's pontoon train, and rejects other purchases before the engine charges money or adds a unit. Multiplayer, map editor, and other scenarios are excluded. The stock AI shop stays off; existing named-site AI repair remains separate.
- The native purchase-limit fields are 8 Union / 2 Confederate; money is 100 / 150, manpower cost 100. These are game parameters, not a historical statement. Do not infer a new inventory rule from the stock purchase counter.
- Art: every registered river center is visibly wet. Resaca's rail and wagon spans follow separate preexisting road/track centerlines. Named crossings have distinct intact/broken sprites, and cut rail has its own state on the three rail bridges. This is operational map art, not a claim that an actual river was 2,000 yards wide. New arbitrary pontoons use their stock unit art, not a custom animated terrain span.
- Verified against the pinned SDK and packed files. [Fresh offline results](../release/waterways-tests.txt) · [Comparison from art files](../release/waterways-crossings.jpg). No Unity in-game purchase, placement, transit, recapture, AI pontoon purchase or reload is claimed. The UI wiring compiles and its hooks resolve, but live acceptance is the next gate.

## Build from pinned inputs

From an isolated checkout with Python (Pillow, NumPy, SciPy) and the pinned 8.5.2 SDK:
1. Extract both 0.6.18 core ZIPs to a working directory. Extract 0.6.16 ground and 0.6.17 northern overlay to another. Do not point this at Steam or a personal save directory.
2. Run `python atlanta/waterways/prepare-release.py WORK CORE_0_6_18/The-Gates-of-Georgia`.
3. Run `python atlanta/waterways/build-waterways-atlas.py INSTALLED_0_6_17_LANDSCAPE WORK/atlas-delta`. The registered water and route files ship alongside the builder.
4. Build `atlanta/arrivals/Runtime/Gates.Arrivals.csproj` and the Ridges and Towns ground runtime at `atlanta/art/ridges-and-towns/Runtime/Gates.Ground.csproj` against `HosSdkReferences`. Check `atlanta/waterways/sdk-check/Check.csproj` with arguments SDK-DIR STAGED-UNITS.csv.
5. Run `python atlanta/waterways/package-waterways.py WORK/stage/The-Gates-of-Georgia WORK/atlas-delta INSTALLED_0_6_17_LANDSCAPE GATES_ARRIVALS_DLL GATES_GROUND_DLL DIST`. It validates the installed footprint, variant dimensions, archive CRCs and exact round-trip payload. `test_release.py` reads the stage under the workspace root or the path set by `GOG_STAGE_ROOT`.
