# Atlanta 0.6.2 · Eyes and guns

## Cavalry

- **Stoneman** is the dedicated scout: four-hex base observation and the stock recon move. The recon unit does not exert a zone of control.
- **McCook and Wheeler** have three-hex base observation (ordinary infantry has two) and use the native zone of control against hostile ground units. They can screen a march, check an approach or uncover targets without inventing new orders or a separate AI. An out-of-ammo formation or one at 35% strength or below cannot screen. The scenario enables fog of war and Zone of Control; keep both on.
- These are opening game roles, not permanent historical titles. The [Official Records' May 2 correspondence](https://upload.wikimedia.org/wikipedia/commons/a/ab/The_war_of_the_rebellion-_a_compilation_of_the_official_records_of_the_Union_and_Confederate_armies_%28IA_cu31924077730202%29.pdf#page=20) gives McCook a flank-covering task; [the Army campaign history](https://history.army.mil/portals/143/Images/Publications/catalog/75-13.pdf#page=14) records Wheeler's monitoring of routes and the historical gap in that screen. The game never forces either occurrence. The native AI still runs the scouts and screens on its side; there is no bespoke mounted AI or cross-turn patrol order.

## Artillery

- **Hood's corps artillery opens on the east spur at Crow Valley**, the approximate sector where [the Georgia Historical Society records artillery on the wooded rise](https://www.georgiahistory.com/ghmi_marker_updated/north-line-daltons-defenses/). The tile is deliberately a corps-scale abstraction, not the exact location of a named battery. The other three artillery positions remain unchanged.
- All four batteries keep the existing move-or-fire rule and a maximum two-hex range, but have only one hex of base observation. Forward units can make a target visible at the second hex; spotting does not let shells pass through a blocking ridge or belt of timber.
- The terrain check uses the registered ATL grid's sampled heights and terrain profiles. It treats adjacent hexes as shared frontage, with tile cover modeled normally. On a two-hex shot, an intervening ridge or woodland can cut the view. When a hex-edge line has two possible intervening hexes, one clear line is enough. This is an operational-scale sight rule, not a weapon or ballistic model.
- The same gate filters player and AI targets, preview damage, direct resolution, and automatic supporting fire. A known attacker already engaging friendly troops is not blocked by the opposing side's fog setting, but terrain and reach still apply. Native ammo, damage, timing, fog and combat remain in charge once a shot is allowed.

## Install and verification

Replace the existing `The-Gates-of-Georgia` folder in the Mods directory and enable HarmonyCore for sightlines. Start a fresh **GOG - Atlanta 1864 - Campaign Return Preview** game on either side for the Crow Valley deployment. Hex of Steel may reapply the updated unit profiles to old saves; back up a game in progress before updating. The terrain map, optional Painted Ground package and counter filenames are unchanged.

Both native saves were parsed against the pinned official SDK. Actual stock screening checks passed for all three mounted profiles, including ammunition and strength limits. The sightline suite exercised the full registered board: 23,747 adjacent pairs, 31,278 clear and 15,593 blocked two-hex pairs, with symmetry checked. Six dated arrivals, existing works, movement costs, railroad and bridge profiles, depots, treasury and all formations were retained. The extended 483-check suite and the packaged saves pass offline; Harmony hooks compile against the official SDK, but the modified highlights, AI behavior and scenario balance were not verified in a running client.
