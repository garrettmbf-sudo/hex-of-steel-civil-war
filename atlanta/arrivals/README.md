# Atlanta 0.2 • Reinforcement roads

For the current build, see [0.3 Rail Supply](RAIL-SUPPLY.md).

**Development preview, not a complete campaign.** The full May 7 board and opening 37 counters stay in place. There are six subsequent counters in three groups:

| Earliest eligible day | Formations | Rear route |
|---|---|---|
| May 12 | Leonidas Polk’s staff and Loring’s Division | Rome, with Kingston reachable over the Rome Railroad |
| May 16 | French’s Division | Rome / Kingston |
| June 8 | Francis P. Blair Jr.’s staff, Leggett’s Division and the 4th Division, XVII Corps | Chattanooga, with Ringgold reachable over the Western & Atlantic |

These are modeled availability dates, not claims about every brigade’s arrival. French was held at Rome, not hidden in the Resaca battle. Blair’s corps historically joined McPherson near Acworth; the game releases it at the rear instead of teleporting it to a front that may not exist. See the [dated sources and notes](../native/reinforcements.json). The [Rome Railroad trace](../native/rome-rail.json) uses USGS sheets from before abandonment and the documented 1848–49 line along the north bank of the Etowah. Its 15-cell native representation follows a legal dry corridor to Kingston. The painted close-up plates remain survey art, not native textures.

## Entry rules

- A living friendly formation can occupy a route but cannot share the arrival cell. A friendly, clear, dry depot or adjoining registered rail siding is legal.
- The rear depot must remain friendly. If the preferred slots are occupied, the alternate only works if connected to the rear base by friendly, still-intact rail. Enemy-held rail hexes, enemy formations, damaged bridges and removed rail break that route.
- If all exits are denied, the unit remains off-map and the same native event can retry. A cleared or recaptured rear route doesn't reset the event clock. A processed event cannot run again. Dates and original coordinates remain in the saved event.
- **HarmonyCore activates scheduled reinforcements.** Without the patch, all six are dormant and the opening scenario still uses stock mechanics. No supplies, command points or combat systems are patched. The loader only targets these two exact 120×67 local scenarios, not other mods, multiplayer, PBEM or the editor.

## Install and offline checks

Extract the single folder `The-Gates-of-Georgia` into Hex of Steel's local Mods directory and enable the mod. Enable your existing HarmonyCore mod loader to use the reinforcement feature. No third-party game or loader DLL is redistributed. In the scenario list choose **GOG - Atlanta 1864 - Campaign Preview - Union** or **Confederate**. Start a new scenario to get the new rail and events; an existing 0.1 save is not converted automatically.

There are 122 passing entry-rule checks on the real 196-edge registered rail graph, including a 135-round closure/reopen exercise. The official SDK compiler built both native saves. It checked event schemas, confirmed the stock method reads both date guards before consuming a native event, and built the optional DLL. The rule tests are not full Harmony execution in the game. Unity/Photon-dependent stock execution wasn't run offline; no live client was requested or used.

## Rebuild

Follow [the native tools setup](../native/README.md), generating data with `prepare.py`, then run the native SDK compiler. Copy `BUILD_DIRECTORY/source/arrivals.txt` to `atlanta/arrivals/Runtime/arrivals.txt`, then:

```sh
dotnet run --project atlanta/arrivals/Check/Check.csproj -- BUILD_DIRECTORY/source/arrivals.txt BUILD_DIRECTORY/source/depots.txt BUILD_DIRECTORY/source/native-maps.json
dotnet build atlanta/arrivals/Runtime/Gates.Arrivals.csproj -p:HosSdkReferences=/absolute/path/to/official/Libraries
```

Put only the authored `Gates.Arrivals.dll` into the mod's `Libraries` folder. The SDK still produces a dependency reference warning for System.Net.Http; the plugin does not use it and the package contains no dependency assemblies.


