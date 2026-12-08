# Atlanta Painted Ground release-gate test

**Status: test build. The Steam gate and two river-width candidates remain open.**

## Installation

Extract all three overlay ZIPs over the published 0.6.24 Southwest Boundary core and 0.6.25 atlas stack through Continuity Audit Fix. The patch contains Painted Ground replacements only and includes the Etowah span. Check [exact-stack.json](evidence/exact-stack.json) for the input build order and archive hashes. Both original scenario files and existing saves use the same movement data. Every archive entry matches the audited single ZIP byte for byte. The parts contain distinct files and may be extracted in any order.

[Part 1](../dist/Atlanta-Painted-Ground-Gate-Test-1-of-3.zip) · [Part 2](../dist/Atlanta-Painted-Ground-Gate-Test-2-of-3.zip) · [Part 3](../dist/Atlanta-Painted-Ground-Gate-Test-3-of-3.zip) · [Part checksums](evidence/distribution-checksums.json)

## What changed

- The existing Gillem’s Bridge approaches join the dry road network on both banks. The southern approach from Marietta now runs through to Atlanta, with a level crossing where it reaches the railroad.
- Four short alternate edges near Dug Gap and south of the Etowah were consolidated into shared routes at campaign scale. The map still serves the same road vertices and reaches both wagon crossings. The authored Chattahoochee approach circuit remains. The artwork consolidates these paths at campaign scale. It makes no claim that four specific historical lanes did not exist. [War Department Atlanta Campaign Map II](https://www.loc.gov/resource/g3921s.cw0132000b/) · [Kingston to Atlanta operational map](https://www.loc.gov/item/99447164/)
- The Etowah rail deck crosses a single transverse channel and meets dry rail on both sides. Both the demolished and untracked plates were repainted. The revised crossing register records 2572 as the Resaca wagon landing, matching the scenario route tests and existing arrival logic. [1864 map of Resaca](https://www.loc.gov/item/2007626730/)
- The 54 river hexes formerly flagged for low central water visibility have a double-wave movement symbol at their centers. This is a movement cue for river-class tiles where the painted channel may be along the edge.

## Verification

| Test | Result |
| --- | --- |
| Native offline check | 253 SDK checks passed, including route, bridge, rail and AI checks across both openings. |
| Bridge states | All ten open span images contact two dry banks. All ten closed images lack a continuous deck across the tested corridor. Separate cut-track images are present for all three rail bridges. |
| Roads and rail | 119 road joins and 210 rail joins. Three new joins passed the connected-stroke screen. The same seven existing bends or overlaps remain palette-screen exceptions with visually continuous crops. |
| River crossings | All 54 symbols were detected in the exact composed atlas. No dry-to-dry edges were found across the registered hydrography in the closure screen. No dry detour within four moves joined the two landings at a named bridge. |
| River width | Reviewed all 13 flags. Making any of 11 cells dry would expose at least one registered river edge. The other two remain marked as width candidates because the painted channel crosses them. |
| Steam | Pending. No local Steam client or installed Hex of Steel was available. Normal and close zoom, the two live starts, grid states, orders from both banks, closure or cut-track behavior, and save/reload still need an exact-build test. |

Consult the ledger for each feature, in-game status, and offline evidence. The broader terrain repaint was outside this candidate's changes.

## River-width disposition

The check uses the exact candidate atlas and both shipped opening maps. Each row records the six shared faces, dry sectors, registered river edges newly exposed by making that one cell dry, and whether doing so splits a shared-edge water component. [Individual results](evidence/river-width-review.csv) · [All 13 atlas crops](evidence/river-width-crops.jpg)

| Reach | Hexes retained with a registered barrier edge | Remaining width candidate |
| --- | --- | --- |
| Tennessee | 10, 11, 207, 273 | 274 |
| Conasauga | 1437, 1970 | |
| Etowah | 4111, 4177, 4458 | |
| Chattahoochee | 5024, 5223 | 5155 |

Removing 274 or 5155 alone in the offline model exposes no registered river edge and does not split the wet component. Both have substantial channel paint in the center, so revising either would require coordinated bank and terrain work. They remain water in this candidate. The single-cell test cannot establish an everywhere one-hex-wide channel or simulate live crossing orders.

[Offline audit log](evidence/gate-audit.log) · [Native SDK log](evidence/gate-sdk.log) · [Before and after](evidence/Atlanta-Gate-Before-After.jpg)
