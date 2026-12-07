# Chickamauga 0.4: independent Hex of Steel playtest

**Status: pending.** SDK and native-file checks passed. No one should count an SDK or file-format check as a live playthrough.

Test the exact [0.4 ZIP](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/blob/00707eff1d467908e2f1c0bd96965a85ff23db40/dist/A%20Nation%20Asunder%20-%20Chickamauga%20Field%20Rules%200.4.zip) at commit `00707eff1d467908e2f1c0bd96965a85ff23db40`. Use the installed full PC client. Record its exact version and OS.

1. **Baseline without DLLs:** install only the mod's `A-Nation-Asunder` folder and disable overlapping Civil War gameplay mods. Start both the Union and Confederate custom scenarios. Compare the human side, season/date, map and unit roster with the briefing.
2. **Play in the client:** move through roads and woods, try to enter the creek away from a bridge, cross a registered bridge, and test a battery's Move or Attack restriction. End turns and confirm the AI acts and the first two reinforcement waves spawn once in the right places. Save just before a wave and reload to test the same transition. Play to the 18-turn assessment and check the winning side against the board. Note any failures to reach the assessment.
3. **Optional Harmony rules:** use a separate run with HarmonyCore and the field rules DLL. Check the startup registration line. Compare infantry with its own HQ nearby versus a different HQ nearby; compare a stationary attack with one after a march, and resupply near an approved rear location versus an ordinary objective. Verify the HUD prediction and enacted result agree. Do not reuse a baseline save unless the client permits it and records the active mods.

**Report:** pass, fail, or blocked for each step. Include exact reproduction clicks, turn and map location for failures. Attach a redacted `Player.log` excerpt and a screenshot or a test save where useful. Do not claim a completed run if the full client, either scenario, or any later stage was unavailable.
