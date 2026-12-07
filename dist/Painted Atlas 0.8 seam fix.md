# Chickamauga Painted Atlas · seam fix

The original painted tiles could show dark hairline gaps where the client-sized sprites were rasterized at smaller zooms. The new sprites bleed a small amount of paper and paint past each hex edge, under the adjoining tile. The map coordinates, roads, crossings, movement costs, elevation data and scenarios are unchanged.

**Fresh install:** use the [original 0.8 Core ZIP](Painted%20Atlas%200.8%20-%201%20Core.zip), plus **all three corrected terrain ZIPs**: [A](Painted%20Atlas%200.8%20seam%20fix%20-%20A.zip), [B](Painted%20Atlas%200.8%20seam%20fix%20-%20B.zip), and [C](Painted%20Atlas%200.8%20seam%20fix%20-%20C.zip). Extract them into one empty folder to produce a single A-Nation-Asunder folder, then follow START HERE from Core. Omit the older terrain ZIPs.

**Already installed 0.8?** Close Hex of Steel and extract all three corrected terrain ZIPs over the same A-Nation-Asunder folder, replacing the 114 terrain PNGs. No replacement map or DLL is required. Existing 0.8 saves use the same art keys and can keep their progress.

Verification: all 114 sprites share the same registered opacity mask. The before/after full-board screen-space coverage test is included in the repository. This is not a claim about a live Steam run.
