# Atlanta 1864 · Campaign Atlas 0.6.25

[Close-zoom before and after](atlas-close-comparison.jpg) · [Full-board before and after](atlas-full-comparison.jpg) · [Package checks](campaign-atlas-checks.txt)

This is a complete replacement for Atlanta’s Painted Ground add-on, built for the unchanged [0.6.24 Atlanta core](RELEASE-0.6.24.md).

## Install
Download **all five parts** and extract each into `MODS` with Hex of Steel closed:

[Part 1](../dist/Atlanta-0.6.25-Campaign-Atlas-1-of-5.zip) · [Part 2](../dist/Atlanta-0.6.25-Campaign-Atlas-2-of-5.zip) · [Part 3](../dist/Atlanta-0.6.25-Campaign-Atlas-3-of-5.zip) · [Part 4](../dist/Atlanta-0.6.25-Campaign-Atlas-4-of-5.zip) · [Part 5](../dist/Atlanta-0.6.25-Campaign-Atlas-5-of-5.zip)

Enable **The Gates of Georgia – Painted Ground** and keep HarmonyCore enabled. If replacing an older atlas, merge over its Painted Ground files. You do not need to install the separate 0.6.16–0.6.22 artwork updates first, and should not lay them over this one. No fresh campaign is required for the art. Starting from an older save still does not retrofit the southwest boundary.

## Road continuity update
Install both parts over the five atlas archives: [Part 1](../dist/Atlanta-0.6.25-Road-Continuity-Update-1-of-2.zip) · [Part 2](../dist/Atlanta-0.6.25-Road-Continuity-Update-2-of-2.zip). The original repaint omitted the dry approach chains at Isom’s, Power’s, and Pace’s ferries, along with two road segments through Dug Gap. The update restores their artwork. The six ferry roads stop short of the deck; open and closed artwork remains tied to the existing crossing state. Dug Gap is still a defended Hill tile. [Before and after](road-continuity-preview.jpg) · [Verification](road-continuity-checks.txt). No gameplay or save changes.

## Resaca road correction
[Download the single Resaca ZIP](../dist/Atlanta-0.6.25-Resaca-Road-Fix.zip) · [Before and after](resaca-loop-before-after.jpg). Extract this **after** the road-continuity update. The old artwork incorrectly drew wagon-road links into the separate railway bridge, completing the loop west of the depot. The art now shows the wagon road through its own crossing and a short local depot approach. No playable hexes, costs, or crossing states were changed. No new campaign required.

[Whole-board route audit and remaining problems](ATLAS-ROUTE-AUDIT.md).

## Etowah rail bridge correction
[Download the Etowah art ZIP](../dist/Atlanta-0.6.25-Bridge-Banks-Fix.zip) · [Before, open, and closed](bridge-banks-before-after.jpg) · [Verification](bridge-banks-checks.txt). Install this after the other 0.6.25 art updates. Etowah’s short river reach now lines up with the existing rails and bridge. The three distinct states remain: working rail bridge, destroyed bridge, and bridge without usable track. No bridge position, move costs, scenario files, or saves were changed. This corrects Etowah only; the other findings in the whole-board audit remain open. The comparison is offline.

## What changed
- The whole board was repainted in the existing geographic registration. The rivers are drawn as continuous channels and banks from the registered geographic traces, rather than broad blue hex shapes. The widths and certain bridge reaches are adapted for legibility at 2,000 yards per hex. This is not a reconstruction of surveyed 1864 channel widths or land cover.
- Roads and rail are drawn as different materials on their registered alignments. This restores artwork continuity where old river paint swallowed the approach; it does not add roads or reopen destroyed spans. All ten managed crossings retain separate artwork states, including cut rail on the three railroad bridges.
- Wooded relief, exposed slopes, and farmland have different palettes. Interpretive field parcels break up the land around towns. Resaca keeps its compact north-bank depot; Dalton and the larger Atlanta blocks have their own streets and building patterns. Minor lanes inside towns are visual only.
- The base atlas is still 132 pixels per square texture. Selected roads, towns, terrain, and bridges have matched 264-pixel art. No full-board close-zoom resolution increase is claimed.

The two scenario maps, southwest boundary, route rules, saves and AI are unchanged. Game movement remains authoritative where the illustration is more detailed than the hex model. The previews are renders from the packaged assets, not from the running Steam client.
