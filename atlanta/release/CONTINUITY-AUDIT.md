# Atlanta atlas: connected-stroke audit

The earlier check established that the expected road or rail colors were
present on either side of a join. This pass tests for a **connected path
of those pixels across the seam**, with a small antialias tolerance. The
composition uses the shipped Harmony DLL's state ordering, 264px plate size,
PNG size cap, and masking formula; it is not a capture from Unity.

## Findings and corrections

- **6017 to 6084, road near Bolton:** both native starts have a road
  across this seam, while the minor creek art cuts through the road
  stroke. Restored the short pale road surface at the water, without
  adding a gameplay bridge or enabling any new movement.
- **4457 to 4524, Etowah railroad:** extended the bridge's southern
  railheads to meet the existing approach. The intact rail now passes the
  connected-stroke check. The destroyed plate was not changed. The
  reconstructed reach still has an angled approach, and the stricter
  dry-bank test finds only one separate land component within the bridge
  sprite. That is not a verified two-bank result; avoid treating it as one.
- **Seven other color-screen flags:** a manual inspection of the flagged
  crops shows continuous artwork at the tight bends and the road/rail
  overlap. They were left alone rather than redrawing them to pass the
  palette check.

| Screen | Before | After |
|---|---:|---:|
| Road joins with connected ink | 116 / 120 | 117 / 120 |
| Rail joins with connected ink | 205 / 210 | 206 / 210 |
| Bridge plates meeting image dimensions and size gates | 23 / 23 | 23 / 23 |
| Open bridge art with deck pixels reaching two distinct dry components | 9 / 10 | 9 / 10 |
| Closed decks detected in the nine two-bank-testable cases | 0 / 9 | 0 / 9 |

Both native scenarios agree on the four closed opening crossings and the
six intact ones, plus Roswell Shallow Ford as a separate non-bridge
movement feature. The update is six atlas files only (five sprites and
one detail index); no terrain types, bridge flags, costs, or scenarios
changed. The visual screen does not establish historical micro-alignment
or substitute for a live game launch.

[Before](continuity-before.jpg) · [After](continuity-after.jpg)

[Flagged crops](continuity-review.jpg) · [Every road/rail join](continuity-joins.csv)
· [Crossing states](continuity-crossings.csv) · [Reproducible checker](../audit/audit-atlas-continuity.py)
· [Archive manifest](../audit/continuity-archive-blobs.json)
