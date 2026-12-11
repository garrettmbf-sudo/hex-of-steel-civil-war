# Mapping guide validation — 11 December 2026

- Reviewed installed official-manual pages 5 and 33 visually, and page 8 for tile inspection. Rendered copies stay local; no manual pages are redistributed with this guide.
- Compared tactical compiler, painter, objective/town generators and operational terrain/crossing work. Distinguished source exports, native fields and unperformed live tests.
- Native property-refresh fixture: 4/4 passed. A per-cell MP3 reverts to profile MP2 when `UpdateTileProperties` is invoked. This does not prove the full load caller chain.
- Read-only exporter: Atlanta staging 8,040 cells / 14 VPs; Vicksburg tactical 2,880 native slots / 16 VPs. Both had no blank, generic or duplicate native VP labels in the inspected files.
- Atlanta profile differences: 211 Railroad values and four names not found in that supplied CSV. These are review findings, not a declaration that all such cells are broken. Vicksburg fixture had zero differences.
- Malformed input rejected. Python syntax check passed. Case-only River/river regression failed before correction and passed afterward.
- Independent factual review corrected overlay-directory instructions, exact-case terrain comparison and the explanation of creek/supply cost consequences.
- No map/mod/save/settings installation or gameplay changes made for this guide. No live game acceptance claimed.

Large source/runtime IL files and manual renders are local research artifacts. The committed guide includes a compact findings report, the small constructed-object fixture and its output, and audit summaries. It does not redistribute game assemblies or complete game-method listings.
