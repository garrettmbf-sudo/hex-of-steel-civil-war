# Atlanta 1864 · Dev Handoff 0.6.23

[Download the latest core](../dist/Atlanta-0.6.23-Dev-Handoff-Core.zip) · [Optional close terrain (unchanged)](../dist/Atlanta-0.6.22-Close-Terrain.zip) · [Two crossing overlays](crossing-overlays-proof.jpg) · [Checks](dev-handoff-checks.txt)

The handoff's 32-file Field Command submission was already integrated in 0.6.20. It is not a second module. Keep the current source and built DLL: the earlier submission would undo the fix for nested wagon-haul adjustments, preservation of native route blocks, and a correction to the test project. Both opening scenarios retain entrenchment levels **2 (Stevenson), 2 (Hood's guns), 3 (Cheatham)**.

The handoff identified fourteen overlay IDs. [0.6.22](RELEASE-0.6.22.md) redrew the twelve actual works without moving their hexes. This build finishes the two aquatic entries: Roswell Shallow Ford gets tapered shallows and a gravel bed on both render paths, and the legacy open Lay's Ferry overlay uses the registered Waterways deck instead of the old clipped sliver. Modern Painted Ground still uses the existing open and closed Waterways sprites for Lay's Ferry. Neither art change makes a closed crossing passable.

Install over the existing Atlanta core with the game closed. Keep the optional Painted Ground and close-terrain packs if already installed. No new campaign required for this art update. The two scenario files, all code binaries, both faction flags, and the title wallpaper within the core are byte-for-byte unchanged from 0.6.22. The current DLL passed SDK preflight and its 909 rule checks; this build was not played in the Steam client.
