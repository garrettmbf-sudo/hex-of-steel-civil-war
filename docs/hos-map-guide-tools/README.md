# Read-only map audit tools

Requires Python 3 and the accompanying `nrbf.py` (copied from the project's existing inert reader). No Python packages, game DLLs or Unity process are needed.

```powershell
python docs/hos-map-guide-tools/audit_hos_map.py "PATH/battle.sav" --tiles-csv "PATH/CSV/Tiles.csv" --out "build/map-audit"
```

Outputs: `audit.json`, `terrain.csv`, `objectives.csv`, `profile-differences.csv`. Native coordinates are x-major `TilesTable` indices, not image pixels or source-stage coordinates. It deliberately fails on unsupported serialization, null tiles or incompatible dimensions.

Review flags are not a historical/geographic verdict. Profile differences need interpretation against all active mods and runtime patches. `Type`/`FilterType` matching is case-sensitive, matching the inspected classifier; boolean spellings are normalized. Missing profiles may be provided by stock data or a different active mod.

The input map is hashed before and after parsing. Existing save types are not instantiated. The decoder accepts raw NRBF or the project's raw-deflate NRBF map format, limits input/decompressed size and rejects unexpected trailing data. It never writes to an input path.

Verified on the staged Atlanta 120×67 map (8,040 cells, 14 objectives) and Vicksburg Assaults 60×48 map (2,880 native slots, 16 objectives). The latter includes native padding beyond its 2,850 source cells; do not confuse source coverage with native array size. Malformed input was rejected. A real-map regression fixture was observed failing before the case-sensitive comparison fix, then passing:

```powershell
python docs/hos-map-guide-tools/check_profile_case.py "PATH/known-profile-matching.sav" "PATH/CSV/Tiles.csv"
```

That fixture creates only a temporary CSV copy, changing a used `River` profile's spelling to `river`. It verifies the mismatch is reported, leaving the original map and CSV unchanged.

These tools do not establish in-game movement, visibility, AI, supply, labels, save/reload correctness or historical accuracy. Follow the acceptance procedure in `../HEX-OF-STEEL-CIVIL-WAR-MAPPING.md`.
