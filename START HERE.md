# A Nation Asunder · Chickamauga Painted Atlas 0.8

1. Download all four 0.8 ZIPs from the repo and extract them into the same new folder. Exit Hex of Steel. Back up the old mod and install the new enclosing `A-Nation-Asunder` folder in the local MODS directory. Keep existing game saves separate.
2. For the **new interface**, enable HarmonyCore and copy **only** `Optional-Harmony/Libraries/Ana.FieldDesk.dll` into `A-Nation-Asunder/Libraries/`. Leave other rules DLLs out for the first pass. The latter folder may need to be created.
3. Start a **fresh** `ANA - Chickamauga 1863 - Union` or `Confederate` from custom scenarios, not an old save. Check Player.log for “ANA Field Desk: 0.8 asset probe” as well as “battlefield toolbar and inspection-panel art enabled.”
4. Inspect infantry, a battery, Wilder’s brigade, and an HQ. Check the toolbar, hover card, extra stats, unit history and Field Orders. Move and fire an infantry brigade and a battery; the gun reports and marching sounds should differ. The infantry should not show an anti-air statistic there. Save/reload, then verify that both sides finish round 18 and the game judges control of Rossville Road.
5. If the UI fails to load, remove only Ana.FieldDesk.dll and restart. The same two native maps can be played from the unpatched interface, including the new timed objective.

The package’s art plate is a preview of included assets, not a Steam screenshot. SDK tests are not a native-client playthrough. See README.md for what was changed and what is not converted.
