# Hood Strikes North 0.7.2: replacement manpower

Both sides still open with 120 replacement manpower. Reilly's authored 9 HP still represents combat strength, not named headcount. The stock infantry fallback charged 1,250 manpower for the usual three-HP replacement action at full supply. Setting `CustomManpowerCost` to 1,200 produces one HP for 33 and the three-HP action for 100. Normal cash, supply, damage and action-point rules still apply. Explicit costs cover all 34 catalog entries. There is no new reinforcement income, and the experimental campaign transition is not enabled.

## Reproduce

1. Rebuild or extract the full 0.7.1 Field Edition into a separate staging directory. Keep an untouched extraction and set `HSN_071_BASE` to its mod directory. The [0.7.1 source instructions](../spring-hill/README.md) supply the two map compilers, model inputs and inert native-save parser.
2. Run `python3 tune_manpower.py` from the staged 0.7.1 source directory containing `Package/`. Re-run the Spring Hill and Columbia map compilers with the staged source directory; the new costs are read from CSV and written into all four .sav files. Do not overwrite changed CSV by rebuilding unrelated earlier art steps.
3. Run `dotnet run -c Release --project CostsTest -p:HosSdkReferences="$HOS_SDK_REFERENCES" -- Package/Hood-Strikes-North-Columbia/CSV/Units.csv`. This checks the native SDK cost method on all 34 counter types. The two maps and their Union/Confederate starts are audited in `python3 verify_full.py`, which generates the full ZIP. Keep existing Field Command and Orders DLLs.
4. Optional compact packaging: run `python3 compact_tiles.py 8` before verification. The compact set preserves visible RGB, fully opaque pixels and zero-alpha pixels; it quantizes only antialiasing on partially transparent tile edges. Both full encodings contain all assets.
