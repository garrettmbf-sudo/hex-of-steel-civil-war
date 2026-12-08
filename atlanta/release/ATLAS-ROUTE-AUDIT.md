# Atlanta 1864 · Whole-board road, rail and crossing audit
**Audit target:** [Atlanta 0.6.24 core + 0.6.25 atlas, Road Continuity and Resaca updates](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/a5fb5bf71f06e5f51f3785bb80affb9a230fbe5d/atlanta). All nine locally inspected ZIPs were matched to their GitHub blobs. The audit reassembled the art in install order, read both shipped maps without running them, and compared the composed art with the registered route data. **No map, runtime, or save files changed in this audit.**

## Bottom line
The route data is not the same as a correct-looking map. The rail graph is connected in the opening registration, and each tested route seam has pixels matching the expected road or rail palette on both sides. But several bridge decks still do not read as spanning their rivers, and some river-class hexes look dry. **I would not certify this atlas as correct at every crossing.** No live Steam check or independent period-map re-survey was performed.

| Item | Coverage | Result |
|---|---|---|
| Roads | 114 native road cells, 119 declared road joins, 6 ferry approach stubs | Every registered join was sampled. Cell **4448** near Gillem’s Bridge has road movement terrain, but no declared dry road art edge. Its two older tagged neighbors are river cells; blindly painting either link would advertise a false crossing. |
| Rail | 211 rail cells, 210 registered joins | A single connected opening graph; every rail flag matches the atlas register and every declared seam was sampled. A palette check does not prove a bridge is on the right side of a bend. |
| River | All 242 active river-class hexes in both starts | 18 flagged for little or no visible water in the central sample. The crops confirm several visibly read as dry land; some others do show river at the edge. |
| Crossings | All 10 bridges, Roswell Shallow Ford, 23 bridge-state textures | Both starts agree on the bridge cells and rail flags. Checked neighboring banks and visually inspected all crossing panels. Every open/closed pair is distinct, plus three rail-cut variants. |

## Findings to fix, not wave away

1. **Etowah railroad bridge (4457):** the rail curves along the bank at the indicated crossing in the current artwork. The modeled bridge has clear bank endpoints, but the painted deck and channel do not line up as a full span. This is the clearest fault.
2. **Milam’s Bridge (4315) and Gillem’s Bridge (4517):** the deck artwork bends into the river instead of reading as a continuous road from dry bank to dry bank. **Lay’s Ferry (2770)** also reads as a partial span when open. Respect the authored landing hexes; do not fix these by activating another crossing.
3. **Chattahoochee ferries:** their opening artwork has no bridge decks, as expected. Power’s and Pace’s have visibly angular or overlong approach stubs. Resaca’s corrected west-side loop is gone and the two crossings still read separately.
4. **Dry-looking river obstruction:** the color screen flagged 18 cells. Examples **4170, 4175, and 5222** read as dry ground around the center in the audit render. The map needs a consistent way to show the whole movement-relevant river hex without turning the channel back into a string of blue hexes.
5. **Confirm tight loops before removing them:** the road-art graph has five independent cycles. One is the documented River Line south-bank chain (centered around 5748–5883). The shorter cycles at **1631–1632–1699**, **4582–4583–4650** (with a nearby alternative via 4651), and **4651–4717–4718** need period-map review or a decision to present them as a generalized junction. The survey can group more than one real connection in adjacent 2,000-yard hexes. A loop in the graph alone is not evidence that a specific road is invented.

## Evidence
- [Every crossing, open and closed](all-atlanta-crossings.jpg) · [Misleading river hexes and road 4448](atlas-geography-flags.jpg)
- Road traces: [1–16](atlas-road-paths-1.jpg), [17–32](atlas-road-paths-2.jpg), [33–35](atlas-road-paths-3.jpg) · [All rail traces](atlas-rail-paths-1.jpg)
- Per-join and per-site evidence: [329 road/rail records](atlas-route-audit.csv), [all 242 river rows](atlas-river-audit.csv), [all bridge rows](atlas-crossing-audit.csv), [run output](full-route-audit.txt)
- [Audit script](../audit/audit-atlas.py). The dry seam screen is a pixel-presence check near the shared edge, not proof that a path never breaks between sample points or that Steam loads the intended texture. Long routes are compressed in the contact sheets. The root issue is alignment between a detailed drawn river and a coarser playable graph, not simply line color.
