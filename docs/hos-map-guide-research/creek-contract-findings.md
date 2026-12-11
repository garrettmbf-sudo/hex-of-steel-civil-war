# Creek, river, road and bridge contract research

Read-only examination, 2026-12-11. No game or mod files changed and no Unity process launched. New files in this directory are research evidence only.

## Scope and provenance

The current installed assembly examined was `C:/Program Files (x86)/Steam/steamapps/common/Hex of Steel/Hex of Steel_Data/Managed/Assembly-CSharp.dll`, SHA256 `AEF8B79CB3581E489335E14831757269DC69B18EA5A66089E17AC1801A31A32D`. Do not assume its implementation is identical to every version labelled 8.5.2 in older repository references.

`tile-native-il.txt`, `river-eligibility-native-il.txt`, and `unitgo-native-il.txt` were generated directly from that assembly using existing `atlanta-visual-upgrade/tools/TraceIL.exe`; source is adjacent `TraceIL.cs`. This is reflection-only IL reading, not execution of game methods. Its branch operands are relative displacements rather than absolute targets, and switch operands are omitted: use an improved decoder before interpreting a switch table.

The attempt to inspect `AI.GetPathToGoal` with this reader failed at `GetMethodBody` with `TypeLoadException` for `System.Collections.Generic.Queue` from the Unity `System` facade. `ai-path-native-il.txt` contains only the type/method inventory and BODY heading, not a decoded body. It is not AI pathing proof.

## Verified distinctions

Native serialized Tile properties include `Name`, `Type`, `FilterType`, `MPCost` (byte), `Bridge`, `Railroad`, and `IsBridgeDestroyed`; runtime fields include `enumType`, `isRoadOrPlain`, `isFrozen`, and neighbors. See `hex-of-steel-civil-war/atlanta-campaign/reference/hos-8.5.2-api.txt:1599`, `:1635`, `:1675`, and `atlanta-visual-upgrade/audit/TileRuntime-il.txt:1`.

`terrainName` is not a native Tile property in the inspected inventory. Any guide using that name must define which source schema it belongs to and show its conversion into native `Name`/`Type`/cost/flags. Renaming an art layer or painting a creek does not change these gameplay fields.

Current native `Tile.SetTileType` first maps `Type=Sea` to enum 1. `FilterType=FilterForest` then takes precedence and maps to enum 8, regardless of later Type branches. Its next branch explicitly maps **Plain, Road, or Bridge** to enum 3 (PLAIN). A later Road-to-enum-4 branch is consequently unreachable for this assembly. Hill maps to 7, Marsh to 5, River to 2, etc. See `tile-native-il.txt` BODY SetTileType, offsets 0000-00ef. Do not rely on an old comment that Bridge is merely an unrecognized type; this assembly explicitly recognizes it in the PLAIN branch. Also do not infer `enumType==ROAD` merely from `Type=Road`.

`MPCost` is separate from passability. `UnitGO.GetPathToTile` caches `Unit.CanMoveOnRivers`, handles destroyed/frozen crossings and native river occupancy rules, then adds the destination tile's `MPCost` on the ordinary land branch (offsets 0631-070c in `unitgo-native-il.txt`). There are unit-specific adjustments and zone-of-control costs; base tile cost is not a universal exact per-step charge.

Native `Unit.CanMoveOnRivers` returns true for `IsAmphibious`, `IsPatrolBoat`, `IsPontoonBridge`, or `Type=Plane`; `IsEngineers` alone is absent. See `river-eligibility-native-il.txt` BODY CanMoveOnRivers. An ordinary unit lacking those flags cannot independently enter an unfrozen River tile through that branch, but allied pontoon occupancy and frozen rivers create exceptions in pathfinding. Therefore **River is not always impassable**.

## Existing creek implementation and limitations

The tactical compiler already models a passable creek by preserving the land tile and adding **+1 MPCost** for `creek=1`, except where `road=1` or `class=water`. See `hex-of-steel-civil-war/atlanta-campaign/tools/StageCompiler/Program.cs:229-238`. This is a whole destination-hex surcharge, not a hexside crossing rule; movement along the creek hex also pays it. The comment labels the values playtest guesses (`:231-232`). Rail alone does not suppress the creek penalty.

The same compiler selects GOG Bridge for water+road and GOG Water for water without road (`:206-215`), copies native fields from named tile CSV profiles (`:192-198`), and maps source Y using `Ty` (`:116`). Its MakeTile does **not** set Railroad; no use of source `rail` establishes native rail traversal in that function. The comment at `:231` explicitly says rail is not drawn / mod has no rail tile. Painted rail and tactical `rail=1` data must not be presented as demonstrated native Railroad behavior.

The bridge-fixing heuristic `tools/Fix-Bridges.ps1:1-9` proposes road=1 across 1-2 water/creek gaps; rail repairs also set road=1. It is a geometric candidate generator, not historical crossing proof. Default mode is a dry run. `-Apply` changes terrain CSVs and `-DeadEnds` broadens candidates. Review each proposed crossing before accepting it.

For operational Atlanta, the latest waterways staged saves were inertly read with `hex-of-steel-civil-war/tools/nrbf.py` and raw-deflate decompression. Both seats are 120x67 / 8040 cells, with 248 River, 10 Bridge-flagged cells and 211 Railroad-flagged cells. Meadow remains MP2, Woodland MP3, Wooded Ridge MP4, Road/Woodland Road MP1, Bridge MP2, and the named Roswell Shallow Ford is Plain MP4. This is not a creek-cost implementation. `native-current.json` is a reduced export (Kind/Artwork/Bridge/Rail), so inspect native saved fields as well.

**Persistence risk:** fresh `tile-refresh-native-il.txt:171-223` shows `Utils.UpdateTileProperties` always copies template Type, FilterType, MPCost, Railroad and Bridge; the non-destructive branch comes later. Native inert fixture `NativeCreekRefreshCheck.cs` directly invoked that method with constructed Tile objects: target MP3 + template MP2 became MP2, and target MP3 + template MP3 stayed MP3, for BOTH nonDestructive=true and false. All four checks passed (`native-mp-refresh-check.txt:1-5`). The fixture does not launch Unity or write saves.

`UpdateTilesData` builds a Name+Season template lookup and calls `UpdateTileProperties`, then `SetRuntimeOptimizations` (`tile-refresh-native-il.txt:96-153`). `GameData.Load` was inspected separately and did not itself call `UpdateTilesData`; the full load caller chain was not established here. Therefore the property-copy/reset is verified, while **reset during a particular load is conditional on that refresh being called**. A one-off per-cell MP increment on a tile retaining an unchanged base profile Name may be replaced during native tile refresh. The tactical compiler precedent alone does not prove persistence. Use a properly defined named CSV tile profile referenced by the save, or prove the chosen per-cell mechanism survives actual load/update/save/reload. New profile artwork/name resolution must also be checked.

## Supply and AI

Native `Tile.GetTileSuppliesPenalty` returns zero immediately for Railroad; otherwise it starts with MPCost and applies enum-specific multipliers. See `tile-native-il.txt` BODY GetTileSuppliesPenalty. Thus raising MPCost on nonrail land also changes the stock supply penalty. Exact terrain multipliers require decoding the omitted switch table.

Native `UnitGO.GetSupplyRouteTilePenalty` calls that method and adds ownership, hostile/neutral territory, destroyed bridge, mountain/sea, freezing, river occupancy and visible enemy occupancy checks. See `unitgo-native-il.txt:3-126`. A map connectivity graph alone is insufficient to certify supply. The river supply branch checks allied visible occupancy, which is not the same predicate as `Unit.CanMoveOnRivers` or the movement branch's pontoon check.

Atlanta Field Command optionally patches BOTH `Tile.GetTileSuppliesPenalty(Unit)` and `UnitGO.GetSupplyRouteTilePenalty(Tile)` with postfixes: `hex-of-steel-civil-war/atlanta/field/Runtime/HaulMod.cs:29-55`. It only applies with its settings, active board, matching formation and optionally ComplexSupplies (`:89-102`). Its weighting prioritizes destroyed bridge, rail, Bridge flag, water, road, then terrain, with bounds (`Rules/Haul.cs:43-83`). Its old Bridge comment at `:58-61` is inaccurate for the current assembly. Check which DLL/settings are actually loaded before attributing these effects to every Civil War map.

AI path choice, engineer deployment, occupied river transit, pontoon removal, destruction and save/reload remain unproven by this research. Do not promise that an MP tweak automatically gives correct AI behavior. Inspect a current AI decoder or perform bounded gameplay acceptance when separately authorized.

## Safe implementation and verification procedure for Claude

1. Identify the actual mod, scenario pair, source builder, CSV profile table, game assembly hash and enabled runtime patches. Keep operational Atlanta and tactical Atlanta campaign pipelines separate.
2. Record per-cell native Name/Type/FilterType/MPCost/Bridge/Railroad/destroyed state before editing. Also inventory source geometry and art separately.
3. Classify each water feature: a passable creek should keep a suitable land Type and a named profile with a calibrated positive cost increment. Reserve River classification for the intended native river behavior. Do not weaken large-river barriers globally to fix creeks.
4. Encode road/bridge exemptions deliberately. Preserve rail flags and banks/approaches. Do not assume painting a plank bridge or setting only Bridge=true on Type=River establishes an ordinary crossing.
5. Build only a staged candidate. Re-read both native saves and CSVs and diff fields; establish that unrelated units, ownership, events, bridges and railroad topology are preserved. Check byte range and cost versus the intended unit MPs.
6. Run source geometry checks and native parser/eligibility fixtures, then prove runtime persistence and representative traversal/supply/AI cases before installation or publishing claims. Required cases include plain creek, wooded creek, road crossing, rail-only crossing, bridge intact/destroyed, allied/enemy pontoon occupancy, frozen river and save/reload.

Existing commands (adapt paths, do not install implicitly):

```powershell
python atlanta-waterways-repair/source/atlanta/waterways/build-native-check.py 'C:/Program Files (x86)/Steam/steamapps/common/Hex of Steel/Hex of Steel_Data/Managed' 'atlanta-waterways-repair/stage/The-Gates-of-Georgia/CSV/Units.csv'
powershell -File hex-of-steel-civil-war/atlanta-campaign/tools/Test-TerrainInput.ps1
powershell -File hex-of-steel-civil-war/atlanta-campaign/tools/Check-Terrain.ps1 -Stage 03-resaca -Show
powershell -File hex-of-steel-civil-war/atlanta-campaign/tools/Fix-Bridges.ps1 -Stage 03-resaca
```

The native pontoon fixture was rerun here and passed **69/69**, actual parser loaded 47 definitions. Its source explicitly excludes Unity deployment/transit proof (`NativePontoonCheck.cs:144-145`). Check-Terrain writes `build/terrain-check.txt`; do not use `-Fill` during a read-only audit. Compile-Stages writes generated saves, accepts an explicit TilesCsv, and defaults to the installed mod's CSV: choose a staged CSV explicitly when building candidates. See `tools/Compile-Stages.ps1:1-17`.

Waterways status remains work in progress, not installation-ready: `atlanta-waterways-repair/source/atlanta/waterways/STATUS.md:1`, `:15-17`.
