# Vicksburg 0.11 · Transport Atlas

Art and presentation update over 0.10. Close Hex of Steel, then merge the archive's ANA-Vicksburg folder into the existing one. Keep HarmonyCore enabled. The update contains no scenario or save files: it works on new 0.10 Campaign starts and saves made on the corrected 0.10 map. It does not upgrade an old-terrain Campaign save. Assaults is untouched.

The roads and Southern Railroad used to sit on top of each other on all 61 railroad edges. Shared corridors now draw the road and track side by side, with both paths meeting their original edges. The two bridge approach edges keep their shared deck. The dark twin rails and sleepers, pale wagon road, timber bridge, rail crossing and ferry landings are easier to tell apart. The wagon road and railroad still use the same native hex network as before. There are no new connections. Small rail stops get distinct roof clusters clear of both lines.

The corrected Campaign now has a 5,292 × 3,968 plate and a 2,646 × 1,984 plate. The loader tries the largest supported new version, then the smaller new version, the 0.10 same-geography plate, or stock native tiles. GPUs capped at 4,096px can use the 2,646px plate. This is a texture compatibility change, not a measured FPS gain. An older Campaign save never displays the corrected 0.10 or 0.11 shore. The crossing damage state still defers to the native sprite.

## Rebuild and check

Use the [River and Bluffs recipe](RIVER-AND-BLUFFS.md), replacing `build_river_campaign.py` with `build_transport_atlas.py` and passing the new HD output to `check_registered_bend.py`. The numbered release check also verifies both JPEG dimensions and the matching water markers. Run `dotnet run --project vicksburg/atlas/check/river-atlas-options` for the texture-limit policy checks. Neither Steam rendering nor low-memory performance was live-tested.
