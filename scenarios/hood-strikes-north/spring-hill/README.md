# Hood Strikes North 0.7.1 — Field Edition

Four native Hex of Steel starts: Union and Confederate editions of Columbia and Spring Hill. Keep the two maps separate for now. There is no campaign carryover or Franklin map in this release.

## Changes from 0.7

- **Spring Hill wagon relay:** Hex of Steel maps the serialized Road tile to its generic Plain enum. Field Orders now reads the native Road type, and files the arrival only when the living, settled, friendly wagon actually occupies Toward Franklin at (14,1). Wrong unit, plain tile, blocked relay, and duplicate filings are refused. This remains an optional record, not a victory condition or supply transfer.
- **Field Command:** Real road tiles now receive road treatment in terrain and haul checks. Intact rail retains the engine's zero rail cost; a broken span is not counted as intact rail. The Corps Clash formation, facing and line-pressure rules remain in place.
- **Field Orders:** One collapsible desk serves the four matching titles and board sizes, preserving separately keyed Columbia and Spring Hill ledgers. Reserve ammo and patrols still draw on the same command budget; a patrol cannot be ordered when there is no turn left for it to report.
- **Maps and briefings:** Four scenario briefings, seven marked tile sprites. Diamond is the scored objective, wheel is a supply point, square and arrow is Spring Hill's north relay. Columbia's deadline is Franklin Pike (38,3), round 12; Spring Hill's is the South Approach (15,21), round 10. Neither wagon park nor the optional relay is the scored hex.

## Reproduce the candidate

1. Use .NET 8, Python 3 with Pillow, NumPy, SciPy and contourpy, and the [official Hex of Steel 8.5.2 SDK reference libraries](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190/Libraries). Point `HOS_SDK_REFERENCES` and `DOTNET_ROOT` at the libraries and SDK directories. The SDK is not redistributed.
2. Start with the exact 0.7 candidate ZIP (SHA-256 `75b03a4b56b82574a474a2f6025cdcfbc19473de1aed7be9db8854b318eaf6b0`). Keep an untouched extraction and set `HSN_07_BASE` to its Hood-Strikes-North-Columbia directory. Copy the baseline mod into this directory's `Package/Hood-Strikes-North-Columbia` without overwriting the tracked 0.7.1 Manifest. Version 0.7 already has the finished counters: **do not rerun counters.py**. Back up the tracked manifest if copying over the folder.
3. Copy `../field-command/Port` here and apply `patch -p1 < spring-field-command.patch`. Then run `python3 stage.py && python3 atlas.py && bash build.sh && python3 badges.py`. Apply badges once to clean tiles. `python3 proof_polish.py` generates an offline board preview (requires DejaVu fonts).
4. Run `"$DOTNET_ROOT/dotnet" run -c Release --project Tests` and `"$DOTNET_ROOT/dotnet" run -c Release --project Seams -p:HosSdkReferences="$HOS_SDK_REFERENCES"`, then `python3 verify.py`. Package the contents of `Package`, not the development directory.

Release ZIP SHA-256: `db22de529eea220bf725c158ec08ab6ec56552988a17fb5a353546b2934124b6`

## Evidence and remaining gate

Both DLLs compiled against 8.5.2. SDK checks exercised native Road → Plain handling and binary round-trip of a fresh ModPropertyBag with both ledgers and a wagon receipt. Offline comparison of the four saves preserved terrain effects, objectives, opening units, facing, and next-map settings; 2,571 asset/data files were unchanged and the seven marked sprites retained their original alpha. The preview is composed from shipped art, not a Steam screenshot. Live Harmony UI, movement, balance, and Steam save/reload still need a client check. No continue button should be enabled until one actual formation handoff is proven without duplication.

Map anchors: [Library of Congress Columbia map](https://www.loc.gov/item/2007627479/), [Spring Hill opening dispositions in the Official Records](https://texashistory.unt.edu/ark:/67531/metapth142228/m1/180/), [NPS Spring Hill account](https://www.nps.gov/civilwar/search-battles-detail.htm?battleCode=tn035).
