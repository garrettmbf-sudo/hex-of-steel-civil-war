# Gates of Georgia 0.6.11 · Release candidate

**New installation:** install the [full 0.6.4 core](../dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip), then merge the [single 0.6.11 cumulative update](../dist/Atlanta%201864%20-%20Gates%20of%20Georgia%200.6.11%20Cumulative.zip). If you already have 0.6.4 or later, you only need the cumulative update. Close the game before merging; keep HarmonyCore enabled. Use a **new campaign** if your save predates 0.6.7. No restart for the updated 0.6.7+ maps. This is a release package for the existing campaign, not a new rules version.

**Optional terrain:** install the [four Resaca Atlas parts](../native/RESACA-0.6.7.md) and finish with the [Oostanaula Crossing Art update](../ground/OOSTANAULA-ART.md). Skip the old 0.6.8 atlas loader and intermediate gameplay patches. Vanilla terrain works without the optional atlas.

## What has evidence

- Clean assembly includes both May 7 scenarios, the latest gameplay DLL, the counter DLL and fourteen existing worksite/bridge plates. The full build and the 0.6.4-plus-cumulative install produce the same core files.
- Resaca road and rail spans are independent, Lay’s Ferry must be built, and the rail cut changes depot output. These and the operational routes have offline checks against the shipped map data and pinned SDK.
- Atlanta remains the objective. The build contains Federal route choices, Confederate counterplay, the day limit and campaign return rules. It is not proof that the AI executes a satisfying full campaign.
- The atlas and bridge states have registered artwork and offline renders. The evidence does not establish live zoom quality, load time or FPS.

## What would make this finished

1. **Clean Steam launch:** both scenarios from a clean Mods folder, then repeat with the optional atlas. Check that the Resaca states render correctly with units, grid and overlays at two practical zoom levels. Confirm no doubled pontoon or incompatible loader.
2. **A short live chain at Resaca:** cut the railway but leave the wagon road, reload, build the ferry with sufficient supplies, and verify the engineer clears the span and the AI can move off the far bank. Repeat with a closed, undersupplied worksite.
3. **Two completed campaign playthroughs:** one with the Confederates holding the northern line longer and one withdrawing earlier. Compare whether Sherman adapts, whether supply constrains or stalls him, whether Atlanta rather than intermediate towns determines the result, and whether the ending and save/reload hold up. Fix blockers and dominant strategies from those runs before more additions.

[Reproducible assembly](assemble.py) builds the full core and the cumulative updater from the pinned source ZIPs in `atlanta/dist`. Run `python atlanta/release/assemble.py atlanta/dist OUTPUT --atlas` to build the optional atlas in one ZIP as well. This command produces archives only; it does not access an existing install or player saves.
