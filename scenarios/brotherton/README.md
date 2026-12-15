# The Fight for Brotherton Field — 0.2 source candidate

Native Hex of Steel. An isolated hypothetical September 19, 1863 division engagement on our registered Chickamauga battlefield: Alexander P. Stewart versus John M. Palmer. Three named infantry brigades, a representative battery and a named HQ on each side. Existing modeled strengths (not exact historic returns). No additional divisions, purchases, research, upkeep or arrivals. 12 rounds, both human sides supported, Confederate first. Hold Brotherton Field as Palmer or seize it as Stewart. Jay’s Mill Road approach is the second major objective to prevent an all-objectives win at opening. Native early objective victory remains possible.

## Build the test package
Requires Python 3, .NET 8 SDK, .NET Framework 4.8 reference assemblies for full profile, and the developer's [pinned SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190) Libraries folder. Install Python verifier: `python -m pip install nrbf==0.1.2 Pillow==11.3.0`.

```
python scenarios/brotherton/build.py --sdk PATH_TO_SDK_Libraries --output Brotherton-0.2.zip
```

Add `--native` for a no-DLL fallback. Build uses an isolated temporary directory and the existing hash-pinned 0.9.1 assembler; it does not touch Steam, existing saves or the original maps. ZIP only written after the compiler, native read-back and package checks succeed. Full profile rebuilds four narrowly scoped Harmony DLLs; requires HarmonyCore separately. Do not activate together with other ANA mods (shared unit keys). Install the A-Nation-Asunder folder from the ZIP; back up existing install outside MODS. Start a fresh scenario, Complex Supplies on, infinite ammo/fuel off.

## Reused
Full 35×30 native board (1015 source hexes), 450-yard registration, corrected atlas, nine roads and four bridge hexes, 111 unit graphics/definitions and nine period sounds, continuous landscape, field desk, assigned HQ command, marching exertion, depot restrictions, artillery move-or-fire and screened support range. Existing ground remains the only board; action is concentrated near Brotherton. No incompatible DLLs or other campaign resets. Development-only rally omitted rather than activate an unverified hook. Supply stocks/receipts and 12-round length are design assumptions, need balance.

## Release gate
Both sides launch in Steam; 10 units, 2 depots; compare HQ in/out of radius and stationary/moved batteries, test road supply and bridge movement, both ownership outcomes at round 12/13, save/reload round six, AI play and ordinary zoom. Source-check.json records authoring assertions, not a compiled or Steam test. Existing art credits retained. 

## 0.2 — Gates of Georgia visual standard
The actual 43-counter GOG pack and faction flag pack are pinned by Git blob ID from the Atlanta branch at 418014b73586cdca5f77b6f259c07af8e6915478. The ten on-map chits reuse GOG's original frame and representative infantry/artillery illustrations, with brigade and division names and the existing Chickamauga named HQ portraits; the original flags are copied byte for byte to ANA country keys. The Confederate badge's CHICKAMAUGA inscription is the original game emblem, not a historically authenticated flag for the day of the battle. Unit IDs, native HP, stats, map and turn limit are unchanged. Full profile also ports GOG's upright sprite-only patch, leaving stored facing, NATO view and transports alone. The proof sheet and per-asset hashes ship with the ZIP. The two 0.1 packages compiled and passed NRBF checks in Actions run 49401672778 (full SHA256 2ec67452d8f6da6dca97f69020a9f00cbb8248954ff027fa0cd92ba97f385663); SDK warnings were present, no client test. 0.2 needs its own build and live acceptance. Existing 0.1 saves retain exact map/formation keys; start fresh for acceptance, not a certified live migration.
