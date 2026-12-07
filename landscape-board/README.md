# Chickamauga Landscape Board · optional add-on for Painted Atlas 0.8

This replaces repeated terrain swatches with **one continuous, registered painting**. You still play the same native 450-yard Hex of Steel battlefield. Snodgrass Hill’s slopes and tree cover cross hex boundaries, the creek banks curve through the valley, and the nine roads stay in their registered corridors. The elevation shading uses the existing sampled topography; field textures and individual woodland brushwork are representative, not a survey of the battlefield in 1863.

## Install or roll back

1. Start from the [current seam-corrected Painted Atlas 0.8 build](../dist/Painted%20Atlas%200.8%20seam%20fix.md).
2. Close Hex of Steel. With [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535) enabled, extract the **Landscape Board Add-on** over your local MODS folder. It adds two files inside your existing A-Nation-Asunder folder: `Landscape/Chickamauga Landscape.jpg` and `Libraries/Ana.Landscape.dll`. It is compatible with the optional Field Desk DLL and doesn't need Field Desk to load.
3. Open either ANA Chickamauga variant. The existing save format, map, overlay settings, counters, controls and gameplay rules do not change. The add-on does not touch official maps, PBEM, multiplayer, or the scenario editor.
4. If you prefer the painted tiles, close the game and remove only Ana.Landscape.dll. The previous tiles are still present.

The SDK verified the renderer hook and placement of all 1,050 pieces, including the map's edge padding. The included preview is drawn from the actual art at the existing game coordinates, not captured in the Steam client. Native Harmony rendering remains to be checked in Steam. Player.log should report `ANA Landscape: 1050 board pieces registered`; the add-on reverts to the stock artwork if registration or art loading fails.

## Rebuild

Use `tools/paint-continuous.py` on the repository's `tools/Data/Chickamauga.json` and `tools/Art/Painted-Atlas-Source.png` with Pillow, NumPy and SciPy. The exact projection, image size, named locations and image checksum are exported with the art. Build the extension against the [developer SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190), passing `-p:HosSdkReferences=PATH_TO_LIBRARIES`. Use CheckLandscape for the hook and coordinate checks. The downloadable ZIP ships only the plug-in, the art, these directions and the SDK report; no SDK libraries, saves or game executables are bundled.
