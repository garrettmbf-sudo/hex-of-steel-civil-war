# Vicksburg 0.8 · The Readable Map (visual test build)

Install over native Vicksburg 0.7, with Hex of Steel closed and HarmonyCore enabled. Merge the archive's `ANA-Vicksburg` folder into the installed mod. The two high-resolution textures are optional and the older atlas remains as a fallback. The installer does not replace installed headquarters portraits, scenario files, or rules.

- Assaults renders at 4,000 × 4,360 pixels; Campaign at 5,292 × 3,968. The native atlas samples 96-pixel tiles instead of 56, with the same world dimensions. This is more rendering detail, not new surveyed geography.
- On the four Vicksburg scenarios, `SetUnitRotation` keeps the printed labels upright without changing unit facing. The counter renderer has a larger local scale and replaces the stock information cluster with a compact strength/readiness line. Selection details remain in the game's normal panel. The updated combat names and illustrations are separate visual elements. Headquarters pictures are retained.
- Movement highlights use a lighter tint. The path and endpoint have smaller line widths. The city labels sit farther below their hex centers. Relief shading is softer and the original roads, rails, works and bridges keep their registration.
- The included rendered previews are north-up. **Experimental native north-up camera:** move the optional `NorthUp.experimental` marker supplied in `Optional North-Up` into your installed `ANA-Vicksburg/Landscape` folder before launching. The trial rolls the camera, compensates mouse-edge/keyboard pan directions, and reorients counters and settlement titles. Remove it and restart to restore the normal view. This is not the default; other stock world markers still need live testing.
- No zoom-based stack totals or territorial-border replacement in this build.

## Verification
Built against the official compatible SDK with zero warnings. Registered all 7,449 scenario hex centers and passed 936,000 software seam probes. Steam rendering, font scale at normal play zoom, camera input, and frame rate remain to be checked on the live game. This release changes visuals only.
