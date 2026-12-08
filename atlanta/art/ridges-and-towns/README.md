# Atlanta 1864 · Ridges and Towns Atlas 0.6.16

[Railroad towns comparison](railroad-towns.jpg) · [Ridges and gaps comparison](ridges-and-gaps.jpg) · [Verification](checks.txt) · [Checksums](SHA256-RIDGES-AND-TOWNS.txt)

**Download all four parts:** [1](../../dist/Atlanta%201864%20-%20Ridges%20and%20Towns%20Atlas%201%20of%204.zip) · [2](../../dist/Atlanta%201864%20-%20Ridges%20and%20Towns%20Atlas%202%20of%204.zip) · [3](../../dist/Atlanta%201864%20-%20Ridges%20and%20Towns%20Atlas%203%20of%204.zip) · [4](../../dist/Atlanta%201864%20-%20Ridges%20and%20Towns%20Atlas%204%20of%204.zip)

Close Hex of Steel, extract all four into Mods, overwrite the files in `The-Gates-of-Georgia-Ground`, and enable **The Gates of Georgia - Painted Ground** alongside the [0.6.15 Atlanta core](../../release/RELEASE-0.6.15.md) and HarmonyCore. The four parts include a complete replacement ground add-on: do not reinstall older Resaca, Oostanaula, or River Line atlas updates afterward. The [north-up add-on](../north-up/README.md) is still optional and separate. No campaign restart for this art update. Use a fresh scenario if an earlier core already stripped the rail flags in your save.

## Artwork

- Rocky Face and the Dalton approaches, Dug Gap and Snake Creek Gap use registered elevation shading to distinguish crest, slope, ravine and pass. The full atlas also gets a restrained color and shadow pass. Fine elevation resampling is confined to the available Dalton–Resaca survey window; this is not a new elevation survey of the southern theater.
- Dalton gets a trackside depot and a street with storefronts and a church. Resaca remains a small north-bank rail village with the rail and wagon crossings separate. Marietta has an angled street grid and a church; Atlanta reads as the largest junction town, with a freight district, depot and residential streets. Ringgold and Kingston are also redrawn. Individual building locations and village lanes are illustrative, not a claim of documented 1864 footprints or new playable roads.
- Twenty-six 264-pixel settlement plates give the main buildings additional detail as you zoom in. Existing bridge and road plates keep their own states. Settlement art is composited around protected transport and water paths, not over them. All 8,040 hex registrations and all 211 authored rail flags are unchanged. This changes no rules, OOB, save format, bridges, or map files.

The loader compiles against the pinned SDK and all four install ZIPs were reassembled and checked offline. The comparisons include the bundled state art and are not Steam screenshots. Live visuals and performance remain unverified.

## Rebuild

Use the original 0.6.12 ground files from the four Resaca Atlas parts plus River Line Atlas, the shipped `ground/Resaca-Atlas-Layout.json`, and the previously registered 30.94 m UTM 16N Dalton–Resaca DEM. The latter has SHA-256 `8308280995fdd28ddd7a239a23dcb02c3e9eeaceca780622ecedcecdf24214c3`. `source/finish-plates.py BASE_LANDSCAPE LAYOUT OUTPUT DEM` builds the graded strips and detail plates with GDAL, NumPy, SciPy, and Pillow. Build the updated C# loader with the pinned SDK, then use `source/package.py OUTPUT BASE_LANDSCAPE BUILT_DLL DIST`.
