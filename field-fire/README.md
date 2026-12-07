# Chickamauga Field Fire

**Latest:** [Battery Drill](BATTERY-DRILL.md) adds a single prepared support volley to the existing field-artillery rules.
Optional artillery sight-line add-on for the two native 35 × 30 **ANA - Chickamauga 1863** scenarios. Compatible with Field Logistics, Field Desk and the Landscape Board; no replacement map or save is needed.

A battery still fires at adjacent targets under the original rules. At two hexes, a crest or wooded intervening hex can hide a target even when another friendly formation can see it. From higher ground, the battery may see over the same obstruction. When a shot follows a shared hexside, either clear trace is enough. These are calibrated board-game abstractions, not eyewitness readings of 1863 vegetation.

This add-on removes obstructed targets from native player targeting and AI selection, blocks a stale attack before ammo or action points are spent, and applies the same check to supporting and returning fire. It cannot extend native range or grant fog-of-war visibility. Outside these native scenarios and on unsupported shots, the stock combat rules apply.

## Install

1. Close Hex of Steel. Enable [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535).
2. Extract the ZIP over your local MODS folder so `Ana.FieldFire.dll` lands in the existing `A-Nation-Asunder/Libraries` folder. It can sit next to the other ANA DLLs. You can remove it again without replacing saves.
3. In a local battle, confirm Player.log reports **ANA Field Fire: registered battery readiness and turn-reset hooks**. Compare a visible two-hex target across a crest against one across open terrain, then an adjacent target. The blocked unit should have no attack marker, and the battery should retain its ammunition and action when a stale shot is refused. Also check that an eligible supporting battery doesn't fire through a screen.
4. The ZIP contains no base game, stock SDK libraries, new scenario, or modified saves.

## What is verified

The compiler and reflection checks passed against the developer SDK. Managed tests verified both saved scenario titles, all four native hook signatures, 11,240 directed two-hex pairs over 1,015 surveyed cells and 2,918 adjacent pairs. Synthetic tests cover an open shot, obstructing woods, a blocking ridge, shooting over the canopy from higher ground, and the shared-hexside case. This is **not a Steam client playthrough**; live targeting, animations and AI behavior still need checking in the installed game.
