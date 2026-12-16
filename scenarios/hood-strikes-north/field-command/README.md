# Columbia Field Command 0.6 candidate

This is the scenario-scoped native port for both original Columbia Atlas
starts (46×33, exact scenario names). It is not a dependency on the
Clash mod, does not ship donor DLLs and does not touch Clash, editors,
PBEM, or realtime multiplayer. Original Atlas map art, roster keys,
unit balance, route geometry, crossing states, objective, and existing
Field Orders remain intact. Reilly and Johnson each begin one adjacent
hex over, and the opening facings are set so each army has a real line.

## Included now

- Friendly lateral lines, live facings, command-color badges and strain.
  No link across a gap or unrelated units. Unlike formations represented
  under an abstract army HQ, Cheatham and Stewart never link as if in
  one division. Worn seams show brass; two linked worn brigades buckle.
- Damaging artillery adds 10 strain per event, capped at 20 per round.
  A damaging frontal infantry hit on a buckled seam adds 8 once per
  round. No bonus on zero damage and no raw HP or terrain-cover strip.
  The enemy stress cue needs two visible endpoints, and hidden units do
  not take part in its drawn line graph.
- Directional works, flank/enfilade, diminishing frontal assaults,
  strain-based damage, command chain/reach, native haul, field
  straggler reform and AI march/attack weighting.
- Atlas markers identify real prepared tiles without reviving the old
  Brotherton art keys. Existing finite Reserve Ammunition, scouting and
  bridge actions remain in the Columbia package. No free ammo delivery
  was imported.

## Build and evidence

From this directory with .NET 8 and the Hex of Steel 8.5.2 reference
assemblies including HarmonyCore's 0Harmony.dll:

```sh
dotnet build Port/HSN.FieldCommand.csproj -c Release -p:HosSdkReferences=/path/to/hos-sdk
dotnet run --project Test/Tests.csproj
dotnet run --project Seams/Seams.csproj -p:HosSdkReferences=/path/to/hos-sdk
```

Runtime is derived from the user's Clash of Corps Preview 2 field module
(source reconstruction of the supplied build) and the Battle Line
Pressure prototype; the originating repo also preserves earlier
Brotherton sources. No game SDK binaries, MMP artwork, or user saves
are vendored here.

For the scenario candidate, apply the compiler patch to the Columbia
Atlas compiler; set Reilly to (25,26) and Johnson to (23,28) in both
Atlas opening manifests before compiling. Keep the original Field Orders
library and generated Atlas assets. `verify_corps.py` runs in the
compiler kit beside its inert `audit_hos_map.py` and `nrbf.py`, with
the prior Atlas Maps directory as its one argument.

**Verified offline:** native SDK compilation, 16 line-pressure tests,
both rosters and exact active-map scope, two opening lines, hook
signatures, native-save facings and positions, terrain/route parity,
and ZIP integrity. **Not verified:** Steam registration, overlays and
normal-zoom visuals, end-to-end live damage/AI, and in-game reload.
Reserve withdrawal/redeployment remains deferred until it can share the
Columbia supply ledger. Spring Hill and Franklin have no validated
scenario OOB and are not enabled. No release gate is waived.
