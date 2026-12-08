# Atlanta 1864 · Retired North-up preview

**North-up is now built into [Atlanta core 0.6.18](../../release/RELEASE-0.6.18.md).** Do not enable the separate preview with the new core.

The notes below describe the historical 0.6.15 preview. For a current install, use the latest core and keep HarmonyCore enabled.

In the original game view, Chattanooga appears to the left of Dalton and Resaca farther right. This preview rotates the two cameras so the Chattanooga end is north and the Atlanta end south. It turns city names, faction flags and unit counters upright at draw time, leaves the terrain and native hex coordinates fixed, and reorients keyboard/edge scrolling. The territorial outline is thinner with muted side colors instead of white. This is a presentation change, not a new map or a redraw of the underlying atlas.

The source compiles against the pinned Hex of Steel SDK. Offline checks passed for all 8,040 native coordinates, compass directions and scenario guards. The preview image uses the exact atlas strips, not Steam. The optional DLL is not live-tested yet. Before making it default, verify panning, zooming, minimap, click-to-select, movement, flag changes on capture, and save/reload in Steam. Check the towns at close zoom. Other scenarios, the editor and multiplayer are excluded.
