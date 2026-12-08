# Gates of Georgia 0.6.12 · Roads to Atlanta

[Core update](../dist/Atlanta%201864%20-%20Roads%20to%20Atlanta%200.6.12.zip) · [Optional atlas and crossing art update](../dist/Atlanta%201864%20-%20River%20Line%20Atlas%200.6.12.zip) · [Checksums](SHA256-0.6.12.txt)

Install over the [0.6.11 cumulative core](../release/RELEASE-0.6.11.md) with Hex of Steel closed and keep HarmonyCore active. **Start a new campaign** for the new road and crossing topology. The update replaces both map files. If you use the optional ground add-on, merge the new atlas update over the four 0.6.7 Resaca Atlas parts. It includes the previous Oostanaula state sprites and replaces the optional ground DLL; don't overwrite it with an older loader. Stock terrain is also supported.

## What changed

- Isom’s Ferry at Sope Creek, Power’s Ferry and Pace’s Ferry are now separate buildable crossings. They start as water barriers in May. The existing named engineer and supply rules govern construction. They do not carry trains or replace the Bolton rail crossing. Roswell remains a higher-cost ford. No July trigger automatically opens a bridge.
- The new approach network uses 25 one-MP road cells. It connects Marietta and the west-bank approaches to the three sites, and connects the east-bank roads toward Atlanta. The colored road lines and native road cells use the same adjacency data. These are operational reconstructions at 2,000 yards per hex, not surveyed road centerlines. Pace’s Ferry is modeled slightly upstream so its deck actually aligns with a river hex in the painted atlas.
- The wagon route through Dug Gap no longer vanishes from the artwork. Its middle hex remains a fortified three-MP hill, not a cheap road crossing.
- No replacement or reassignment of generals, and no added army commander unit. Sherman directs the Federal campaign but is not a separate counter. The 39 opening pieces on each scenario and all eight individually credited headquarters images were checked against the shipped roster. Division art is representative and this is not an exhaustive new historical order-of-battle verification.

[Chattahoochee approaches, before and after](proof/Chattahoochee%20roads.jpg) · [Dug Gap, before and after](proof/Dug%20Gap%20road.jpg) · [Installed counter sheet](proof/counters.jpg)

## What the checks establish

[Board audit](proof/BOARD-CHECKS.txt) checks both board coordinate sets, 23,747 native adjacencies, all 211 rail flags, all 24 atlas strips, 101 original surveyed road edges, the new approaches and bridge costs, and exact counter/roster IDs. Seven survey edges still terminate at modeled river barriers and are not shown as usable crossings. [105 checks](proof/CROSSING-CHECKS.txt) re-ran the existing north Georgia crossing and railway checks against the new compiled maps. Both DLLs compiled. The images are **offline atlas proofs**, not Steam screenshots, and no live AI playthrough or final visual QA is claimed.

Historical controls: [1864 tracing of Atlanta and Chattahoochee roads, ferries and fords](https://www.loc.gov/item/2006459230/), [wartime sketch of Schofield’s crossing](https://www.loc.gov/item/2006459201/), [Georgia Historical Society on Power’s Ferry](https://www.georgiahistory.com/ghmi_marker_updated/powers-ferry/), and [the Cumberland Army at Power’s and Pace’s](https://www.georgiahistory.com/ghmi_marker_updated/the-cumberland-army-to-powers-paces-ferries/).
