# Gates of Georgia 0.6.13 · Playtest Candidate

[Download the cumulative update](../dist/Atlanta%201864%20-%20Gates%20of%20Georgia%200.6.13%20Cumulative.zip) · [Checksums](SHA256-GATES-0.6.13.txt) · [Packaged map report](from-install.log)

**Installed Atlanta 0.6.4 or later:** close the game, merge this one update into Mods, and keep HarmonyCore enabled. **First install:** install the [0.6.4 core](../dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip) first, then this update. Don't install any intermediate gameplay patches afterward. If you already started your campaign on the 0.6.12 or 0.6.13 board, you can keep that save. If it predates the 0.6.12 board, start a new campaign for the Chattahoochee roads and crossings.

**Optional art:** install the [four Resaca Atlas parts](../native/RESACA-0.6.7.md), then the [River Line Atlas update](../polish/CHATTACHOOCHEE-0.6.12.md). The latter supersedes the old Oostanaula and pontoon art loaders. The game is also playable on stock terrain.

For an offline reproducible build from the original ZIPs, run `python atlanta/release/assemble-current.py atlanta/dist OUTPUT --atlas`. This produces a fresh full core, a cumulative update and a complete optional atlas ZIP. It never modifies a Mods folder or reads player files.

## Evidence from this candidate

- The clean core and the base-plus-cumulative overlay produce identical mod files: 114 files, both scenarios, both runtime libraries, and all expected bridge assets. Two builds produced byte-identical archives.
- The packaged maps passed 237 tests. In a short offline exercise on each map, the planner waited for a ferry to be constructed, crossed, stepped off, and continued toward Atlanta after the bridge was cut behind it. All three ferry sites were exercised.
- This does **not** run movement animation, Harmony callbacks under Unity, the full stock Federal AI loop, or an actual Steam campaign.

## Steam release gates

1. **Load and render:** start both opening scenarios after a clean install. Repeat with the optional atlas. Check lettering, river/road registration and crossing state changes at ordinary and close zoom. Save, quit and reload.
2. **Run the live crossing chain:** at Resaca or the Chattahoochee, deny construction to an unsupplied engineer, reopen a route and complete the work, then make the AI use an available crossing. Check that a pontoon never restores rail freight, and that a cut crossing stops routing new infantry to it. Capture a screenshot of the working span and note the native game version.
3. **Finish two campaigns with different defenses:** hold further north in one and withdraw earlier in the other. Record which route the Union actually uses, its supply state, when it changes its approach, and how the campaign ends. If the same plan dominates, or the army stalls, fix that before adding features.

**Ship only after those checks pass on the packaged build.** A successful offline route exercise is not evidence of a balanced campaign.
