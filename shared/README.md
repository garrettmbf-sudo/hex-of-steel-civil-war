# Shared art catalog

Use one source catalog across standalone battles. The master artwork stays where its provenance and build inputs already live; this index does not make a new asset pack or redistribute a Workshop file.

| Asset | Canonical source | How to use it |
| --- | --- | --- |
| Named commander portraits | [Identity index (JSON)](../commander-assets/commanders.json) · [CSV](../commander-assets/commanders.csv) · [provenance and formats](../commander-assets/README.md) | Match the full name and side. Pin the source revision for each build. The named handoff supplied third-party art and does not grant redistribution rights. |
| Generic Union and Confederate role illustrations | [Role art and credits](../tools/Art) | Reuse original project-owned source where cleared. Keep scenario-specific frames, lettering and placement in the standalone. Generic staff art is not a likeness. |
| Original terrain paint materials | [Swatches](../tools/Art/Painted-Atlas-Source.png) · [method and credits](../tools/Art/Painted-Atlas-Art-Direction.md) | Use as materials only. Roads, rivers, elevation and hex registration belong to each scenario. |
| Vicksburg-specific named counters | [Counter provenance](https://github.com/garrettmbf-sudo/hex-of-steel-vicksburg-campaign/blob/main/vicksburg/counter-trial/SOURCES.md) | Reference portraits by individual source and credit; the Vicksburg counter frame remains a local derivative. |

For each build, record the repo, commit, source path, attribution/permission and generated output path. Build-time assets should be pinned; players should receive only the files allowed in that battle's install, not the art library or a runtime Git dependency. Use [the asset manifest](assets.json) for the point-in-time pins. Do not assume a ZIP's presence grants permission to publish it.
