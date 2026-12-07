# Atlanta 0.6.1 · The Dalton line

The May 7 opening now includes four fortified sectors: **Rocky Face crest, Crow Valley, the eastern spur and Dug Gap**. Cheatham begins on the crest and Stevenson begins on the valley line. The east spur and Dug Gap have no opening divisional unit. This represents the disposition at operational scale, not exact brigade positions or a claim that the gap was historically unguarded. No extra troops or arrivals were created.

| Sector | Movement to enter | Previous cover | Prepared ground |
|---|---:|---:|---:|
| Rocky Face crest | 4 | 24% | 34% |
| Crow Valley | 3 | 12% | 26% |
| East Spur | 2 | 0% | 22% |
| Dug Gap | 3 | 24% | 34% |

These are total tile cover ratings, not bonuses added to the old ratings. They use the existing terrain calculation, including the Atlanta infantry correction with HarmonyCore. No unit receives free personal entrenchment at the start. Normal entrenchment can still build the usual way. Either side gets the tile's cover if it occupies the works. At 2,000 yards per hex this is a sector-wide cover value, not a directional trench or a reconstruction of individual firing positions. The existing movement costs, every railway, bridge and depot, and all arrival dates remain unchanged. Mill Creek Gap stays open as road and rail; no permanent flood or impassable wall was added. Snake Creek Gap has no prepared position. The defenses do not require or force a historical battle or withdrawal. Later Kennesaw and Atlanta works are not on the May 7 board.

## Maps and evidence

- The [Whitfield County designation report](https://cms1files.revize.com/whitfield/Documents/Services%20%26%20Resources/history/DesignationRFR_Addendum2020AddedAcreage.pdf) identifies existing Confederate stone breastworks along the Rocky Face crest north of Mill Creek and the stone-to-earth transition on the descent toward Crow Valley. The [Georgia Historical Society marker for the north line](https://www.georgiahistory.com/ghmi_marker_updated/north-line-daltons-defenses/) corroborates the cross-valley line and its extension to the eastern rise. The exact edge of that continuation is uncertain at game scale; East Spur is a modeled representative cell.
- The [1864 Library of Congress Dalton map](https://www.loc.gov/item/99447330/) and the [Georgia Historical Society Dug Gap marker](https://www.georgiahistory.com/ghmi_marker_updated/dug-gap/) place the separate guarded pass. Native sectors and source notes are in [the works register](dalton-works.json).
- The small illustrated stone walls and earth banks mark the registered sectors. They are part of the included native tiles. With HarmonyCore, an extra transparent plate draws each work over the optional Painted Ground art in the same hex; the high-resolution map itself does not need to be downloaded again. This visual hook was compiled against the official SDK, not checked in a running Unity client.

## Install and verify

Replace `The-Gates-of-Georgia` in the Hex of Steel Mods directory with the supplied folder. Keep HarmonyCore enabled and start either **GOG - Atlanta 1864 - Campaign Return Preview** scenario for the new terrain and opening positions. Existing saves aren't rewritten. The 43 counters remain included.

Both packaged maps were compared against 0.6.0: precisely four terrain profiles and two opening positions changed. Readback checked that all movement costs, transport and depot positions, treasuries and six dated arrivals stayed intact. The regression suite covers rail, arrival, objective and cover rules. See [the checks](Checks.txt). No live playtest or balance sign-off is claimed.
