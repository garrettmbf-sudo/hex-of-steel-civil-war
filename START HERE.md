# Chickamauga 1863 · Complete Test Build 0.9.1

One download, one mod folder. Both sides play in the native Hex of Steel game. This release combines the seam-corrected Painted Atlas, the newer Field Logistics scenarios, and all four Harmony add-ons, including the 0.9.1 command and artillery fixes. The native scenarios are unchanged.

## Download and prepare on Windows

[Download the private 0.9.1 package](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/archive/refs/heads/chickamauga-0.9.1-download.zip). Sign in to GitHub if needed. Extract the outer ZIP to a short path, such as your Downloads folder, then open the extracted folder and run:

```powershell
.\Prepare-Chickamauga.ps1
```

That makes `Chickamauga-Full-Ready`. Add `-Native` instead for a no-DLL fallback. The script checks all component and payload hashes, builds only inside the extracted download, and never opens Steam or modifies your MODS folder. If your Windows policy blocks downloaded scripts, review the script and follow your normal approved process; the Python builder below works too. If you already have a preassembled test ZIP, skip directly to Play.

## Play

1. In Hex of Steel, use the Mods screen to open the local MODS folder, then **close the game**.
2. If you have an earlier `A-Nation-Asunder` in MODS, move it to a backup **outside** MODS. Copy only `A-Nation-Asunder` from the ready folder (or a preassembled ZIP) into MODS. Do not merge with an older install. This does not touch your game saves.
3. For the **full** build, install and enable [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535) separately. Enable A Nation Asunder. For the **native-only** fallback, use the native ZIP, or move the mod's `Libraries` folder outside MODS before opening the game. The fallback keeps the corrected terrain and logistics but disables the continuous landscape, revised interface, command rules and artillery sight screens. Read the combat update note for the two gameplay corrections.
4. Choose `ANA - Chickamauga 1863 - Union` or `ANA - Chickamauga 1863 - Confederate` from custom scenarios, or resume a save from the 0.9 package. Use **Complex Supplies**, with infinite ammo and fuel off, to test the road-traced supply rules. Older saves will not inherit the new depot setup.
5. Both sides finish round 18 before the road deadline is assessed, barring an earlier native objective victory. The full build applies the Field Desk fix that removes dependence on whose turn is active. The fallback relies on the stock evaluator.

To reverse the install, close the game, remove the new mod folder and put back your backup. Keep the archive and the matching game save together when reporting a bug.

## What's in the two builds

| Feature | Native only | Full with HarmonyCore |
| --- | --- | --- |
| Seam-corrected tiles, named counters, period sounds | Yes | Yes |
| Two native scenarios, roads/crossings, wagon parks, Rossville Road deadline | Yes | Yes |
| Continuous terrain painting and period interface | No | Yes |
| Assigned headquarters rules, marching exertion and blocked-arrival retry | No | Yes |
| Two-hex artillery screening by woods and crests | No | Yes |

## Steam acceptance pass

This is a **private test package**, not a certification of the Windows Steam client. First open both sides and inspect the terrain, counters and gunfire. In the full build, check Player.log for each ANA module's registration, the Field Desk asset probe and the Landscape board registration. Compare a brigade with and without its assigned HQ and a stationary versus relocated battery. Check bridge movement and an occupied reinforcement entry, then save/reload and test the round-18 rollover. If a failure appears in Full but not in Native, reinstall Full and test with a single ANA DLL at a time, starting with Field Desk. Don't report a publisher's old client log as evidence for this build.

The package includes the file-level build manifest. To rebuild from the eight pinned archives under `dist/`, run `python tools/build-chickamauga-complete.py --output Chickamauga-Full.zip` from the repo root. Add `--native` for the no-DLL profile. For source, known gaps and the SDK checks, see the [project repository](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war). The package does not include HarmonyCore, Hex of Steel, or any game SDK binaries.

## Ready folder

After preparation, the ready folder's A-Nation-Asunder directory is the mod. Do not copy the outer download or the dist directory into MODS.
