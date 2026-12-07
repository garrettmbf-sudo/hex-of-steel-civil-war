# The Gates of Georgia: native campaign-return preview 0.6.6

**A development build, not the finished Atlanta campaign.** Two native Hex of Steel saves start May 7, 1864, on the same 8,040-cell board: one commanding the Federal side and the other Johnston’s Army of Tennessee. The opening board works without the plugin; [HarmonyCore unlocks conditional reinforcement arrivals](../arrivals/README.md). The terrain uses existing Chickamauga field-kit art. The painted close-ups in `atlanta/previews` show more detail than the installed mod at this stage.

## Install the preview

Extract the single folder `The-Gates-of-Georgia` from the ZIP to the user’s Hex of Steel **Mods** directory, enable it in the game’s mod menu, and look for **GOG - Atlanta 1864 - Campaign Return Preview - Union/Confederate** in the scenario list. The new country/unit/tile keys begin with `GOG`, so this does not replace the Chickamauga or Vicksburg saves. For the native supply system, choose Complex Supplies with infinite ammo/fuel off.

See [0.6.6 native engineers](ENGINEERS-0.6.6.md), [0.6.5 persistent fieldworks](FIELDWORKS-0.6.5.md), [0.6.4 finite replacements](REPLACEMENTS-0.6.4.md), [0.6.3 Roswell Shallow Ford](ROSWELL-0.6.3.md), [0.6.2 cavalry and artillery observation](OBSERVATION-0.6.2.md), [0.6.1 Dalton works](DALTON-0.6.1.md), [0.6 terrain and installation](TERRAIN-0.6.md) and [0.5.2 changes](AUDIT-0.5.2.md) for the resupply budget and reinforcement checks.

## What the build checks

The authoring program uses [the official Hex of Steel example mod’s SDK assemblies](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190/Libraries). It parses the mod’s CSVs, instantiates stock tiles and units, checks 47,494 directed neighbor links against projected geography, verifies roads and hills as native terrain, and confirms standard land formations are not eligible to cross native river tiles. Fourteen stock depot locations pass friendly/hostile supply-source checks. The native tile-neighbor rail graph links Chattanooga through to Lovejoy; removing each rail bridge in isolation breaks the through line. Resolution of an Atlanta objective at the round limit passes both ownership cases for both sides. This is not a test of actual in-game logistics, the AI, or how the client displays the board.

- **River topology:** 253 River cells, five native Bridge tiles, and the non-rail Roswell ford. Other conditional sites do not become native bridges. The build blocks all 638 mapped river-intersecting edges except the five bridges and one ford using native water cells. This is a tile approximation; compared with the survey, one Etowah approach cell shifts by one hex so the bridge cannot be bypassed by two adjoining rail cells. The survey and higher-resolution plates are unchanged. Smaller tributaries and construction of new pontoon sites are not implemented. Engineers can use the stock bridge action, with matching intact and destroyed art.
- **May 7 force sample:** 39 counters at modeled assembly areas including Johnston, Hardee, Hood, Thomas, McPherson and Schofield; historically named divisions; and selected cavalry and abstracted artillery counters. Strength ratings are game values, not effectives. The packaged counter set uses archival portraits for headquarters. A native date limit is set to 135 daily rounds. Six scheduled counters now expand the two armies, with [dated eligibility and rear-area route rules](../arrivals/README.md). Atlanta siege works, historical command transitions, are not yet implemented. This build adds a bounded [target preference overlay](../arrivals/OPERATIONS.md), not a replacement AI. See [roster records](opening.json) and [the Atlanta implementation plan](../DEVELOPMENT_PLAN.md).
- **Topography:** Woodland and relief now have native movement and cover effects. Painted Ground remains a separate optional art add-on.

## Rebuild from source

1. Get the repo’s original [Field Service 0.7.1 art and CSV templates](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/ea90d15d68e95e1fd2cdc64cf68fff8f4bb18baf/A-Nation-Asunder), **not** the base game's assets. The exact revision is pinned.
2. Obtain the example SDK above. Build on .NET 8; Python needs Pillow and either pyproj or GDAL Python bindings.
3. From the repository root, run:

```sh
python atlanta/native/prepare.py atlanta FIELD_SERVICE_ART_DIRECTORY BUILD_DIRECTORY
dotnet run --project atlanta/native/Build.csproj -- EXAMPLE_SDK_LIBRARIES BUILD_DIRECTORY
```

The compiler only serializes its newly constructed files; it never deserializes an incoming save. SDK/game DLLs are not in the release ZIP. The optional reinforcement DLL is authored for this mod. GUIDs are freshly assigned per save, so rebuilds can differ byte-for-byte. See the published output and tags in `Checks.txt` and `native-map-report.json`.




