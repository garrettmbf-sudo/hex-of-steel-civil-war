# Spring Hill — Keep the Pike Open

**0.7 native candidate** for Hood Strikes North; two Spring Hill starts plus the unaltered Columbia 0.6 maps. One folder, three strictly scoped Harmony modules, four starts. Install and place the new scenario from **Solo → Custom Scenarios**. This is not an automatic campaign transition.

## What plays differently here

- The deadline objective is the junction on the **south approach** to Columbia Pike `(15,21)`; not the town, wagon park, or northbound relay. Confederate moves first; winner is the holder at the close of round 10. Spring's result patch evaluates the owning side, not whoever has initiative when the engine evaluates the result.
- **Wagner → Lane / Bradley** and **Cleburne → Lowrey / Govan** give each player a genuine opening brigade seam. Infantry has to be in true adjacent lateral hexes with compatible facing and the same immediate command. Shells must do actual damage to add strain. The existing stress cap, buckled seam rule, visibility protections, facing, support and route rules are retained. Brown and Bate are composite formation counters, not neighboring brigades from a common division.
- The Union train is a player-moved, non-capturing counter. It starts at `(14,24)`, south of the fight. **File wagon arrival** is a separate, no-CP field return at **Toward Franklin** `(14,1)`; it is not a second victory trigger. It requires that exact live counter at the friendly road relay; it won't credit another unit, a blocked/hostile exit, or a duplicate. The wagon stays on the board, and its confirmed final move cannot be undone through the wagon's undo flag. No AI-specific convoy work was added.
- A wagon route is not a line of battle: the native road path is 24 steps in the empty terrain graph. Cutting the southern junction disconnects the marked road route, not every legal off-road maneuver. NPS history and the reports inform the sketch; the grid is not a survey or a claim of exact brigade hexes.
- The Field Orders desk starts with two points and four reserve ammo; issue and scouting compete. One order per round and no free treasury refill. Spring Hill uses its own key and two local patrol sectors; the old Columbia desk never fires on a Spring Hill map. The short creek is not treated as an impassable river.

## Rebuild

1. Use the official [8.5.2 SDK reference libraries](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190/Libraries), .NET 8 SDK, and Python 3 with Pillow, NumPy, SciPy and contourpy. Set `HOS_SDK_REFERENCES` to the reference libraries and `DOTNET_ROOT` to the directory with the SDK's dotnet executable. The SDK is not included.
2. Extract the exact Columbia 0.6 candidate ZIP (SHA-256 `aa68efb967d805d1f908ca11b2a0e7f47d35efd169c7a29444d7f1639efc9446`) twice. Keep one original; copy its mod folder into `Package` here. Do not run the stock or a legacy Clash DLL over this build.
3. Copy `../field-command/Port` into this directory and apply `patch -p1 < spring-field-command.patch` from this directory. Then `python stage.py; python atlas.py; python counters.py; bash build.sh`. These build Spring Hill using the original Columbia art and runtime as a baseline without rewriting its saves. Run the counter transform only once per fresh baseline.
4. `"$DOTNET_ROOT/dotnet" run -c Release --project Tests` and `"$DOTNET_ROOT/dotnet" run -c Release --project Seams -p:HosSdkReferences="$HOS_SDK_REFERENCES"`. Set `HSN_COLUMBIA_BASE` to the untouched mod folder, then `python verify.py`. Use `python proof.py` for an offline illustrated board with annotation added separately from game UI. The verify script inspects serializations inertly.

### Release evidence

- The 8.5.2 SDK parsed both generated saves and checked stock result logic for both player perspectives at the deadline; Spring's Harmony registration signatures resolved.
- Both playable starts have 24 counters, the two same-command opening links, and exactly one scored map objective. Serialized train begins south of it; cut graph blocks the marked road. Engine movement, AI, visuals, and persisted save/reload are **not** Game-client tested.
- 1,020 Spring tiles, 99 symmetric road joins, 30 rail joins, and 42 creek joins. 1,545 Columbia files matched byte-for-byte and the 19 original units kept their rows and IDs.
- Pure tests exercise command chain, exact adjacency, pressure and fog guards, convoy result parsing/rejection, finite ammo and next-turn patrol reporting.
- Combined candidate ZIP SHA-256 `75b03a4b56b82574a474a2f6025cdcfbc19473de1aed7be9db8854b318eaf6b0`.

### Next campaign gate

Prove one real Columbia → Spring Hill transfer before enabling any continue button. Transfer eligible brigades by stable scenario/counter identity; replace the matching placeholder with actual strength and eligible supply, don't spawn a second counter. The Cheatham aggregate at Columbia is not any one of Spring Hill's constituent units, and a wagon arrival is not a crate count. For Franklin, make the wagon return and actual surviving formation arrivals independent evidence. Preserve an unlinked fallback until result-screen and fresh/save-reload tests pass in Steam. Do not require Garrett to rerun the whole scenario to test a hook.

Historical anchors: [Official Records opening dispositions](https://texashistory.unt.edu/ark:/67531/metapth142228/m1/180/), [NPS Register narrative](https://npgallery.nps.gov/GetAsset/71330ca4-6710-41b8-ad9b-77d0e03f2925), [NPS battle summary](https://www.nps.gov/civilwar/search-battles-detail.htm?battleCode=tn035). No commercial board art is redistributed.
