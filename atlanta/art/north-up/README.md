# Atlanta 1864 · North-up view preview

[Download the optional preview](../../dist/Atlanta%201864%20-%20North-Up%20View%20Preview.zip) · [North-up atlas proof](north-up-proof.jpg) · [Offline orientation checks](north-up-checks.txt)

Use over the [0.6.15 core](../../release/RELEASE-0.6.15.md). Close Hex of Steel, extract into Mods, and enable **The Gates of Georgia - North-up Preview** alongside Atlanta and HarmonyCore. If you use painted terrain, leave the current atlas in place. This is a separate mod: disable it and reopen the game to return to the original view. You do not need to replace a campaign save to try the view.

In the original game view, Chattanooga appears to the left of Dalton and Resaca farther right. This preview rotates the two cameras so the Chattanooga end is north and the Atlanta end south. It turns city names, faction flags and unit counters upright at draw time, leaves the terrain and native hex coordinates fixed, and reorients keyboard/edge scrolling. The territorial outline is thinner with muted side colors instead of white. This is a presentation change, not a new map or a redraw of the underlying atlas.

The source compiles against the pinned Hex of Steel SDK. Offline checks passed for all 8,040 native coordinates, compass directions and scenario guards. The preview image uses the exact atlas strips, not Steam. The optional DLL is not live-tested yet. Before making it default, verify panning, zooming, minimap, click-to-select, movement, flag changes on capture, and save/reload in Steam. Check the towns at close zoom. Other scenarios, the editor and multiplayer are excluded.
