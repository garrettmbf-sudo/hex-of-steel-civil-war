# Atlanta 0.3 • Keep the railheads open

A tactical success can separate a forward depot from the railroad without making the depot disappear. This adds a small district-level reserve on top of the native Complex Supplies system. It does not replace the native supply pathfinder, deduct ammunition twice, spawn wagons, or give a free refill when a bridge is repaired.

## The railroad system

- **Federal receipts:** Chattanooga. Reaching Ringgold or points south does not turn those places into unlimited depots.
- **Confederate receipts:** the Macon & Western continuation represented at Lovejoy’s Station, and the Georgia Railroad continuation represented at Stone Mountain Station. These are off-board receipt proxies, not claims that shipments originated in those two towns.
- The 15-cell Georgia Railroad extension runs from Atlanta through Decatur to Stone Mountain. The line was digitized from the georeferenced [USGS Atlanta sheet](https://prd-tnm.s3.amazonaws.com/StagedProducts/Maps/HistoricalTopo/PDF/GA/125000/GA_Atlanta_247677_1895_125000_geo.pdf) and checked against [Georgia’s historic railroad survey](https://dlg.usg.edu/record/dlg_ggpd_s-ga-bt700-pr4-bm1-b2018-br3-belec-p-btext). It is an operational-scale trace on the existing hex grid. A cut at Jonesborough isolates the southern approach, not Atlanta by itself. Decatur and the eastern line become an independent problem.
- An intact track connection must run all the way back to a source belonging to the depot’s current side. Enemy-held hexes, enemy formations, removed track and destroyed bridges break that connection. Rome and Kingston are linked but are not unlimited external supply sources. Separate reinforcements from Rome still use the 0.2 entry rules.
- This is the modeled network. The Atlanta & West Point line, additional local supply, bridge repair balancing and dedicated operational AI priorities are future work. The enemy does not yet have a custom railroad strategy.

## What happens to an isolated depot

The turn-boundary ledger covers 14 depots. At opening connected depots have six abstract reserve steps. On a subsequent round, an isolated depot spends one step; a connected depot regains two. Output is a multiplier on **native** output, after any normal penalties:

| State | Output multiplier |
|---|---:|
| Rail connected, full reserves | 100% of native |
| 4–6 steps but not connected/full | 70% of native |
| 1–3 steps | 35% of native |
| No steps | 0% |

For example, a fully stocked Atlanta isolated from both incoming lines exhausts its depot after six daily checks. Restore either line and an empty depot issues at 35%, then 70%, then normal output on the third check. Occupying a depot salvages at most two of its existing steps. It never creates stores in an empty depot or grants access to the previous owner’s external sources. Dedicated mobile supply units and unrelated stock sources are left alone. Reports identify only the human player's own changed depots.

## Install and verification

Extract the `The-Gates-of-Georgia` folder into Hex of Steel's Mods directory. Replace the old Atlanta mod folder rather than leaving copies of both. Enable HarmonyCore and use **Complex Supplies** with infinite ammo/fuel off. Select **GOG - Atlanta 1864 - Rail Campaign Preview - Union** or **Confederate**. Start a new 0.3 scenario to get the eastern rail and its ledger. Without HarmonyCore the same scenarios retain stock supplies and the six optional reinforcement events remain dormant.

Both native builds passed SDK checks. The offline harness ran 301 checks including the saved opening ledger, both one-line cuts, loss of both routes, depletion and recovery, blocked arrivals, and capture with no free stocks. This verifies the compiled scenarios and rules harness, not client execution of Harmony, live game balance, or stock AI choices. The published atlas plates are still separate; the installed map uses reusable field-kit terrain.

## Rebuild

Follow [0.2 build instructions](README.md), but copy **both** `BUILD_DIRECTORY/source/arrivals.txt` and `BUILD_DIRECTORY/source/depots.txt` to the Runtime folder before compiling the authored DLL. Run the check project with these arguments:
```sh
dotnet run --project atlanta/arrivals/Check/Check.csproj -- BUILD_DIRECTORY/source/arrivals.txt BUILD_DIRECTORY/source/depots.txt BUILD_DIRECTORY/source/native-maps.json
```

