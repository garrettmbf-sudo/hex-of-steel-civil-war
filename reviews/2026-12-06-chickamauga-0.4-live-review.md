# Chickamauga 0.4: live-client review for Dotbot

## Verdict

The build is a useful native scenario prototype, but its current artwork fails the requested standard of an authentic Civil War game. The user's reaction after seeing it in Hex of Steel was: **“The artwork in the test absolutely sucks.”** Treat that as failed visual acceptance, not a request for a minor color adjustment.

Continue from the working native scenario, but replace the placeholder visual system before calling the presentation ready. SDK validation and a successful launch do not establish historical authenticity, visual quality, or a completed playtest.

## Build and evidence

- Package: `A Nation Asunder - Chickamauga Field Rules 0.4.zip`, from commit `00707eff1d467908e2f1c0bd96965a85ff23db40`.
- Downloaded bytes: 708,251. Independently verified Git blob SHA-1: `5a35c905a92f612c43e56d7164f6e7b5e0b37fcf`.
- Client: full Steam PC version **Hex of Steel 8.5.2**, Unity 2022.3.62f3, Windows NT build 26300.9974.
- Baseline configuration: only `A-Nation-Asunder` active; no optional transport or field-rules DLLs installed for this run.
- The pre-existing game was stuck loading unavailable Workshop mods and logged a collection-modified exception. Original settings and log were backed up, the active-mod list was isolated, and the client restarted successfully. That initial loader failure predates this package and is not attributed to Dotbot.
- Native screenshots, original-package bytes, a later autosave and log snapshots are retained in the local playtest evidence folder.

## Artwork: failed acceptance

1. **The unit artwork reads as placeholder symbols.** Infantry uses repeated simplified human silhouettes; artillery and headquarters use similarly generic icons. Naming many formations does not make their visual identity distinct. The scene does not convey the uniforms, equipment or officers of Chickamauga.
2. **Named commanders have no recognizable likenesses in the tested build.** Generic HQ marks discard one of the strongest available sources: the supplied named portrait archive. A player should be able to recognize Cleburne, Hood, Cheatham, Baird and the other commanders, with the correct person attached to the correct HQ.
3. **The battlefield terrain is visually confusing.** Several visible wooded/high-ground areas read as circular stone ruins, craters or fortifications rather than woodland and relief. Audit the native tile-name/type/graphics mapping and then inspect the result in the client. This is an observed appearance problem; its underlying cause is not yet proven.
4. **The counters give weak formation identity at the normal zoom.** Repeated imagery and dense numeric overlays dominate. Brigade/battery identity, branch and command affiliation need a readable visual hierarchy. Differentiation must survive actual game zoom levels.
5. **Period flags, uniforms and weapons need an evidence trail.** A blue-versus-brown palette is side recognition, not historical authentication. Do not assign one supposed Confederate battle flag to every formation. Do not imply a representative painting verifies a regiment's clothing or a battery's exact gun inventory.
6. **Sound needs attention too.** The observed run logged 292 instances of `PlayOneShot was called with a null AudioClip.` Audit attack/movement sound assignments and confirm period sound playback in the client. No root cause is asserted from the warning alone.

## Required art direction

- Use the supplied named portraits for real commander likenesses. Preserve identity; do not substitute a similarly named officer. In particular, keep Richard W. Johnson separate from Bushrod Johnson, and Joseph J. Reynolds separate from John F. Reynolds.
- Use period troop, cavalry, gun and support illustrations already supplied in the CW2 archive. Keep original source attribution and mark representative equipment honestly.
- Depict and label Wilder as **mounted infantry**, rather than turning his brigade into generic saber cavalry. The National Park Service identifies the brigade's Spencer repeating rifles: [NPS Chickamauga interpretation](https://www.nps.gov/chch/planyourvisit/151st-anniversary-of-the-battle-of-chickamauga.htm).
- Provide both illustrated unit art and a clean labeled counter option. Prioritize silhouette, officer face, unit identity and branch over ornamental borders.
- Validate every image at the game's actual zoom levels on the actual terrain, including native health/action overlays. An attractive contact sheet is insufficient.
- Keep the exact existing `Country + Name` keys so graphics can be integrated without breaking placements or the command-assignment rules.

## Live-playtest status

| Check | Result | Evidence and limit |
| --- | --- | --- |
| Exact requested 0.4 package | PASS | Downloaded archive matched the Git blob hash above. |
| Install baseline without DLLs | PASS | Only A-Nation-Asunder active after a backed-up isolation of the previous mod selection. |
| Both scenario entries discoverable | PASS | Union and Confederate entries appeared in the native scenario browser. |
| Confederate scenario runs in the full client | PASS, limited | Observed native map, unit graphics, named locations and September 19, 1863 date. A later autosave identifies the Confederate scenario, human Confederacy and AI Union. Initial launch involved manual user input, so it is not a completely controlled reproduction. |
| AI executes turns | PASS, limited | Observed alternating sides, movement/combat changes and autosaves during the run. This is not a validation of AI tactical quality. |
| Separate Union-side launch | NOT YET TESTED | Listing the Union scenario is not proof that its playthrough works. |
| Controlled roads/woods, creek/bridge and Move or Attack checks | NOT YET TESTED | No measured, reproducible controlled comparisons completed. |
| First two waves spawn exactly once; save/reload before a wave | NOT YET TESTED | Later-game progress cannot establish this transition correctly. |
| Correct 18-turn assessment | NOT VERIFIED | The observed game UI and autosave reached turn 20 with an 18-turn limit. No assessment result was captured. Manual interaction occurred during this run, so reproduce before attributing a defect to the scenario. |
| Optional Harmony registration and rules | NOT YET TESTED | DLLs were deliberately absent from the baseline run. |

## Runtime error requiring reproduction

The log contains a `NullReferenceException` during a player-configuration change:

```text
NullReferenceException: Object reference not set to an instance of an object
  at UnitGO.RemoveFogOfWarAroundUnit ()
  at MapGO.RemoveFogOfWarAroundUnits ()
  at TurnManager.DiplomacyChanged (System.Boolean p_refreshBorders)
  at DiplomacyGO.SwapPlayerConfiguration (Player p_player)
```

This happened during the run in which manual interaction was detected. Investigate the configuration-change path, fog-of-war state and native scenario initialization. Do not describe it as an ordinary-turn crash or claim a specific missing field without a controlled reproduction.

## Parallel art handoff

A separate source-based art package has been exported locally with **111 illustrated unit sprites, 111 alternate counters and 36 named commander portraits**, including all 22 named HQs in the scenario roster. It has **not** been installed into the tested baseline, so its previews must not be confused with the artwork criticized above.

Both sets preserve the native keys. Automated checks and an independent review confirmed filename coverage, 1024×1024 RGBA unit images with transparent margins, 212×308 portraits and recorded output hashes. Those checks establish a usable art handoff, not independent authentication of every supplied likeness or live game visual acceptance. The original artists retain their rights.

## Next acceptance gate

Integrate the source-based art, correct terrain appearance, audit sound references, and show an actual in-game screenshot at ordinary playing zoom. Then complete the outstanding controlled tests for both sides, reinforcement/save transitions, victory assessment and the optional rules. Keep visual acceptance and gameplay acceptance as separate results.
