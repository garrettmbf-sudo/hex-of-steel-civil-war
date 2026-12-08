# Chickamauga 0.9.1 · Officers and batteries

For the full native **Hex of Steel** build with HarmonyCore enabled. Two gameplay defects were found against the developer's SDK:

- **Headquarters weren't helping.** The native aura scales from the HQ's attack stats, which are intentionally zero. A named infantry brigade now gets **one point in the native command damage breakdown** when it would otherwise do positive damage at that stage, it is at least half strength, and its own active HQ is in range and at least half strength. Other divisions' staff don't substitute. This doesn't arm HQ counters or guarantee a hit through cover. It uses the assigned HQ's native radius (two hexes in the current roster) and applies to the player and AI equally.
- **A nearby battery could support fire into a target outside its own range.** The base support check can measure from the unit being defended. Field Fire now verifies distance from the gun, then checks its existing crest/woods line of sight. A battery that moved or swapped on its last activation cannot fire or support until its next activation resets the native movement counters. Guns with no ammo or embarked/on trains remain unavailable. This uses existing move-or-fire state; it is not a new stance menu. Stock handling of legal stationary fire, restricted retaliation, and ammo costs remains intact.

Both changes apply only to the two local ANA Chickamauga scenarios. Multiplayer, PBEM, the editor and stock scenarios are unchanged. Same maps and saves; no conversion or restart of a campaign required.

## Install over 0.9

With the game closed, back up the existing `A-Nation-Asunder/Libraries` folder **outside** MODS. Extract the patch and merge its `A-Nation-Asunder` folder into the existing local install. Replace only `Ana.FieldRules.dll` and `Ana.FieldFire.dll`; keep Field Desk and Landscape. If you have never installed Chickamauga, start with the [full package instructions](Chickamauga%200.9%20install.md).

## Verification

Both extensions build with zero warnings against the [pinned developer SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190). The managed checks cover 19 command/scoping cases, 910 real-board support range triangles, 11,240 two-hex sight lines, 2,918 adjacent lines and separate movement, ammo and terrain fixtures. This is not a Windows Steam playthrough or a balance certification.

Next live comparison: on each side, compare the native forecast with the correct headquarters at distance two and then three, with another HQ left adjacent. Offer the same enemy attack to a stationary and a relocated battery. Check a battery three hexes away and a legal screened shot at distance two, then reload the relocated battery save before the enemy takes its turn.
