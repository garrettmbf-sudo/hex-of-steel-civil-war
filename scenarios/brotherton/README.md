# The Fight for Brotherton Field — 0.1 source candidate

Native Hex of Steel. An isolated hypothetical September 19, 1863 division engagement on our registered Chickamauga battlefield: Alexander P. Stewart versus John M. Palmer. Three named infantry brigades, a representative battery and a named HQ on each side. Existing modeled strengths (not exact historic returns). No additional divisions, purchases, research, upkeep or arrivals. 12 rounds, both human sides supported, Confederate first. Hold Brotherton Field as Palmer or seize it as Stewart. Jay’s Mill Road approach is the second major objective to prevent an all-objectives win at opening. Native early objective victory remains possible.

## Build the test package
Requires Python 3, .NET 8 SDK, .NET Framework 4.8 reference assemblies for full profile, and the developer's [pinned SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190) Libraries folder. Install Python verifier: `python -m pip install nrbf==0.1.2`.

```
python scenarios/brotherton/build.py --sdk PATH_TO_SDK_Libraries --output Brotherton-0.1.zip
```

Add `--native` for a no-DLL fallback. Build uses an isolated temporary directory and the existing hash-pinned 0.9.1 assembler; it does not touch Steam, existing saves or the original maps. ZIP only written after the compiler, native read-back and package checks succeed. Full profile rebuilds four narrowly scoped Harmony DLLs; requires HarmonyCore separately. Do not activate together with other ANA mods (shared unit keys). Install the A-Nation-Asunder folder from the ZIP; back up existing install outside MODS. Start a fresh scenario, Complex Supplies on, infinite ammo/fuel off.

## Reused
Full 35×30 native board (1015 source hexes), 450-yard registration, corrected atlas, nine roads and four bridge hexes, 111 unit graphics/definitions and nine period sounds, continuous landscape, field desk, assigned HQ command, marching exertion, depot restrictions, artillery move-or-fire and screened support range. Existing ground remains the only board; action is concentrated near Brotherton. No incompatible DLLs or other campaign resets. Development-only rally omitted rather than activate an unverified hook. Supply stocks/receipts and 12-round length are design assumptions, need balance.

## Release gate
Both sides launch in Steam; 10 units, 2 depots; compare HQ in/out of radius and stationary/moved batteries, test road supply and bridge movement, both ownership outcomes at round 12/13, save/reload round six, AI play and ordinary zoom. Source-check.json records authoring assertions, not a compiled or Steam test. Existing art credits retained. 
