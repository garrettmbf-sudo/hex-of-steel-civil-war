# Atlanta 1864 · Field Command 0.6.20

**[Download the current Atlanta update](../dist/Atlanta-0.6.20-Field-Command.zip)** · [Verification](field-command-checks.txt) · [Module source](../field/README.md)

## Install
1. Close Hex of Steel. Start with the existing [Atlanta 0.6.18 installation](RELEASE-0.6.18.md) and active HarmonyCore. Extract this ZIP into Mods and overwrite its files. Do not install the earlier 0.6.19 core over this one. Keep the retired North-up Preview disabled.
2. If you want the optional [painted river atlas](RELEASE-0.6.19.md), apply only its three artwork parts over the 0.6.17 base. It is not required.
3. Start a **new** Union or Confederate campaign. An existing save will not get the edited opening placements or engineering flags. The ZIP contains authored scenario maps, not personal saves.

## What changed
Claude's Field Command module adds directional works, flanking and repeated frontal assault modifiers, persistent fatigue, commander proximity and rail/road haul costs. AI changes adjust activation order and the relative appeal of attacks; they are not an independent operational planner. Combat modifiers use the stock damage breakdown. Both opening maps now start Stevenson and Hood's corps artillery at entrenchment level 2 and Cheatham at level 3.

The combined build preserves the Waterways engineers, pontoon store, north-up display and flags. Integration fixes the offline test project's invalid XML comment and removes a duplicate supply adjustment. The old code applied haul at two nested points and could turn a native blocked route into an expensive but passable one. The revised module applies the adjustment once and leaves native route blocks in place.

## First playtest
Check for the Field Command status message on scenario start. At Dalton, compare the battle preview from the front and from the flank of the same defended position. The multiplier gap is unusually wide in the starting settings, so check whether a flank is rewarding without routinely making divisions collapse in one or two exchanges. Compare with [stock combat settings](../field/presets/stock-combat.txt), then verify that breaking and restoring the railroad changes supply and that a pontoon cannot restore rail service. Check fatigue across save and reload.

The module compiled against the pinned SDK and passed 909 offline checks; the two scenario edits were verified byte-for-byte. **This combined build has not been playtested inside Hex of Steel.**
