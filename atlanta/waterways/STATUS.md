# Work in progress — not an installation-ready release

User requested full Atlanta 0.6.18, approved flags, visibly hex-wide functional rivers, better Resaca road/bridge approaches, native engineer crossings, and purchased pontoons with Union abundance and Confederate scarcity.

## Verified and staged

- Official 0.6.18 update verified against Git blob SHA1 `22fb2b8db896666c8e72b1c2ccaf51af98f74e3e`; full existing 0.6.17 terrain prerequisite preserved in staging.
- Root cause of engineer crossing defect: Atlanta omitted the stock Engineers profile's `IsAmphibious` and `IsPontoonBridge` flags. Both CSV profiles and two starting engineers in each staged scenario have those native flags restored.
- Two purchased pontoon definitions use the native static pontoon profile and `BuiltByEngineers=true`. Campaign purchase caps: Union 8, Confederacy 2. Money costs: 100 and 150. Native manpower cost: 100. These are playtest assumptions, not historical inventories. Purchase caps count cumulative purchases, including losses.
- Actual Hex of Steel 8.5.2 CSV parsing, shipped profile comparison, river movement eligibility and purchase-cap checks: **69/69 passed**.
- Four geometry tests pass: wide water footprint, joined water sockets, junction preservation, rounded road bends.

## Unfinished

- Source painter changes are provisional. Full water/road render, state-specific bridge plates and compatibility with existing town plates remain unverified.
- No live Unity test of purchase, deployment, troop transit, spent engineers, occupied water, bridge destruction or save/reload has happened.
- No repaired release has been installed. The user's installed game remains the previously verified 0.6.17 terrain with 0.6.15 core until the repair is ready.
- A preexisting directory lock makes directory-level replacement unsafe. The prior install recovered its backup successfully and then used a verified file-by-file update. Use that method for final install.

## Continue

Native verification:

```powershell
python atlanta/waterways/build-native-check.py 'PATH/Hex of Steel_Data/Managed' 'PATH/STAGED/CSV/Units.csv'
```

Geometry tests require NumPy, SciPy and Pillow. The current local checkout has those dependencies already in `atlanta-visual-upgrade/.python`; no download is needed.

Source base: `19d6415983a1751d02ee12477cf4d9eef9e8ecc5`, branch `codex/atlanta-waterways`. The other modder's branch is unchanged.
