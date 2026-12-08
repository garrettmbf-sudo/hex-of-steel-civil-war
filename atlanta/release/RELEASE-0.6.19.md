# Atlanta 1864 · Waterways 0.6.19 playtest

**[Download the core update](../dist/Atlanta-0.6.19-Waterways-Core.zip)** · [Offline checks and hashes](waterways-tests.txt) · [Map comparison](waterways-crossings.jpg)

1. Start from [Atlanta core 0.6.18](RELEASE-0.6.18.md), with HarmonyCore enabled and the separate North-up Preview disabled. Close Hex of Steel. Extract the Waterways core ZIP into Mods, overwriting its files. The core includes north-up and both approved faction flags.
2. **Optional painted waterways.** Install all three: [1](../dist/Atlanta-0.6.19-Waterways-Art-1-of-3.zip), [2](../dist/Atlanta-0.6.19-Waterways-Art-2-of-3.zip), [3](../dist/Atlanta-0.6.19-Waterways-Art-3-of-3.zip). Extract into Mods **over** [the 0.6.17 illustrated atlas](../art/illustrated-north/README.md) and keep Painted Ground enabled. Use all three together. The older art still works with the new core if you skip this pack.
3. **Start a fresh Union or Confederate scenario** to get the corrected opening engineers. Keep older saves as backups; the ZIP does not edit them.

## What to test first

Open the Store's **Building** category. It should contain only that side's pontoon train, not infantry or new artillery. Earn the required funds, purchase one, and place it from reserves beside an unspent engineer at an unbridged river hex. Check that a friendly unit can use the crossing, that an occupied hex or a spent engineer blocks placement, and that removing the pontoon closes passage again. Check that a pontoon does not restore a cut railroad bridge. Repeat after save/reload.

Place the first test away from a named ferry: arbitrary river sites are the point of this pass. Compare the Resaca wagon and rail bridges, then check a destroyed crossing and a cut rail line. The atlas represents playable channels, not literal surveyed river widths.

The native map tests reproduced the existing Resaca, rail-state and Chattahoochee checks on both shipped boards. The Steam client has **not** been run for this playtest. Stock AI buying remains disabled; its existing engineer logic still handles the permanent and named crossings. [Development status](../waterways/STATUS.md)
