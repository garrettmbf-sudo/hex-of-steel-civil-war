# The Gates of Georgia — implementation and release plan

**Owner:** Dotbot and collaborating developers. **Status:** approved development direction, not implemented functionality. **Track:** standalone native Hex of Steel campaign, not a browser game or a dependency on the Living Command sandbox.

## 1. Product and scope

One continuous operational campaign from May 7, 1864, to a meaningful result, with September 18 as the initial design deadline (135 inclusive daily slots; verify the engine's round/date convention). Both sides playable. Sherman, Thomas, McPherson and Schofield face Johnston's Army of Tennessee; later arrivals and command changes must respect actual availability. Historical engagements are possibilities, not compulsory scenario transitions.

The player makes decisions about concentration, maneuver, field defense, withdrawal, counterattack, rail communications, reserves and Atlanta's isolation. The AI must play a coherent opposing campaign. The first release is a complete playable operational game, not a tactical battle generator, political RPG or separate simulation engine.

**Design rule:** use native Hex of Steel behavior wherever it is sufficient; extend only specific, proven gaps via HarmonyCore. Existing extensions are starting points, not evidence of compatibility with Atlanta. No free AI resources, teleporting supplies, historical resets or forced historical battles.

## 2. Preserve the registered map and improve the art

The existing Stage 1 survey is the baseline: UTM 16N, 2,000-yard center spacing, 8,040 hexes, 33 controls, Chattanooga–Lovejoy's Station. This is larger than Vicksburg's 4,599 campaign hexes and is provisional until a native performance pass. Do not quietly alter scale, crop away strategic flank routes or redraw the playable lattice to fit an illustration. If performance is unacceptable, compare an explicitly documented crop or coarser grid against the original.

The supplied northern (Dalton/Snake Creek Gap/Resaca) and southern (Kennesaw/Atlanta/Jonesborough) field plates are promising relief/registration drafts, not finished terrain or live screenshots. Keep their quiet colors, readable labels, light hex grid and broad geographic continuity. Current visual gaps: roads besides the main rail alignment, recognizable town footprints, distinct rail/road treatments, discernible vegetation and cultivated ground, crossing artwork, and readable ridge/pass silhouettes. These are next-pass requirements, not reasons to discard the survey.

- Recover the Chickamauga Painted Atlas continuous-world material and seam-fix techniques and Vicksburg 0.9 Continuous Ground renderer. Use original art and source-backed geometry. Start with the existing 112-pixel sprite sampling and test higher resolution only where it improves live clarity and fits GPU limits.
- Render woodland canopies, fields, Georgia clay roads, period buildings, railroad depots and industrial Atlanta from registered game data. Avoid blanket mottled texture, identical-looking terrain classes, modern sprawl and oversized decorative objects. Use subtle hex lines; terrain and occupied hex remain evident.
- Register period roads, the Western & Atlantic and southern/eastern rail links (including Rome, Georgia, Macon & Western, Atlanta & West Point where in scope), major rivers, tributaries, passes and crossing approaches. Modern GIS is a control, not proof of an 1864 route; verify against period maps. Mark uncertain geometry in provenance.
- Make Rocky Face Ridge and its passes, Snake Creek Gap, Resaca/Oostanaula, Etowah, Allatoona, Dallas/New Hope/Pickett's Mill, Kennesaw, Chattahoochee, Atlanta/Decatur/East Point and Jonesborough meaningful movement/defense/communications locations. Retain sufficient lateral space to bypass defensive lines.
- Bridge, ferry and ford art must agree with actual native terrain and crossing rules. A bridge flag on River terrain alone may not make a legal crossing (see Chickamauga Field Service 0.7.1). Verify approach cells and destroyed bridge presentation. Lay's Ferry and other possible crossings are not automatically operational at the opening.
- Draw roads and rail from the same registered topology as the native map; do not infer directional restrictions the engine does not support. Later works should arise from actual entrenchment or historically available positions, not be granted to every historical site on May 7.
- Use tiled/page textures or fallback art if supported. Prove seam-free rendering, road joins, hitboxes, counter placement and frame rate at whole-board, normal and maximum zoom in Windows Steam. A static preview is not a game capture.

## 3. Historical forces and counters

Use the existing Atlanta source research as reference, including the user-supplied `atlanta-is-ours-source-2026-11-27.zip` when accessible to the developer. Inspect the actual archive and record its hash and useful files; do not assume it was imported by Stage 1. Do not copy proprietary board art, tables or the old application engine. Independently verify May 7 organization, strengths, arrival dates and command affiliations from historical sources.

Division-scale infantry is the default operational maneuver unit; cavalry and selected artillery/engineering/HQ pieces must make sense at 2,000 yards. Preserve historically named subordinate brigades in descriptive records where helpful; no mandatory separate brigade casualty simulation. Distinguish the three Federal armies and their corps, and Confederate Hardee/Hood commands and historically available reinforcements; do not preload later Polk formations or promote later commanders prematurely. Use permanent unique native keys. Disable research, ahistorical procurement and unbounded reinforcement.

Reuse Chickamauga named illustrated counters, period portraits and restrained Field Desk styling, and the Vicksburg upright labels/readiness treatment. Proper names, authentic equipment, army/corps affiliation, strength/readiness, recognizable branches, no oversized portraits or crowded modern symbols. Aim for readable counter art at play zoom, not only a beautiful enlarged plate. Test fit and actual counter-to-hex alignment.

## 4. Implementation boundaries

| Feature | First-release approach | Risk or gate |
| --- | --- | --- |
| Movement, combat, fog, dates, saves | Native scenarios and stock mechanics | Verify actual turn cadence, movement costs, combat and both side launches |
| Map/counters/period UI | Existing Atlas and Field Desk visual hooks | Scope to exact Atlanta scenarios; preserve controls and no-DLL baseline |
| Roads/rail/bridges | Native terrain and transport first | Check legal route, cut/repair behavior and supply effects; no decorative-only strategic connections |
| Resupply | Native ammunition, resupply, supply centers and transport | Confirm actual stock behavior before introducing extra state; do not blindly rename fuel without testing infantry semantics |
| Finite depots and isolation | Bounded Vicksburg-style extension if native supply is insufficient | One authoritative route eligibility check and stock ledger; prevent double charging and phantom receipts |
| HQ | Named native headquarters and own-command bonus adapted from existing rules | Verify divisional scaling and no unrelated HQ bonus |
| Entrenchment | Native first | Persistent geographic fieldworks only if proven extension can save/reload and apply correctly |
| Reinforcement | Native timed arrivals plus scoped blocked-entry retry where necessary | Friendly legal arrival points, no duplicates, no spawn through enemy lines |
| AI | Native local AI plus tested objective/priority influence | Major risk; prove supported hooks before implementing a strategic planner |
| Victory | Native objective/deadline baseline; concise supplemental assessment | Test both sides and early termination; custom win condition only after proven hook |

Do not invent separate wagon agents, locomotives, couriers, hospitals, individual officer politics, granular brigade XP, custom activation engine or economic model. Optional later additions: interactive opening War Council, Richmond dispatches, conditional appointments, fatigue beyond native readiness, additional fieldwork levels, elaborate campaign records. None should block first release.

## 5. Strategic gameplay and logistical design

The first playable version must permit: defend Dalton or concentrate near Resaca; screen or exploit Snake Creek Gap; turn a ridge or attempt an assault; defend or cross the Etowah and Chattahoochee; bypass via Dallas; hold Kennesaw or withdraw; threaten Atlanta's railroads via wide maneuver; counterattack separated forces; withdraw to preserve the army.

Use actual map routes and finite supply constraints, not event cards forcing these choices. The Western & Atlantic is the Federal logistical backbone; Atlanta's connections south and east are Confederate lifelines. A cut should interrupt the affected route, not magically eliminate every available depot. Reopening it should restore access according to capacity and stock, not instantly refill an army. Off-map receipts must be finite and use actual friendly entry links.

If the native engine supports most of this, do not replace it. Where necessary, adapt Vicksburg's finite magazine, route test, gradual relief and quartermaster dispatches. Abstract delivery capacity rather than tracking individual vehicles. Test a supplied army, a cut route, an alternate route, depletion, a repaired route and save/reload. Native stock and custom stores must not both deduct the same consumption.

Opening: initially use a clear briefing and manual deployment/orders or a small number of tested choices using real units. Add interactive War Council only if scenario initialization and persistence hooks are reliable. No magical strategic bonuses.

## 6. AI: feasibility gate before major development

Native AI is the baseline for movement, pathfinding, combat and resupply. Read the current `codex/vicksburg-union-ai` design/work log and inspect actual compatible SDK methods before deciding how to influence objectives. Do not assume proposed hooks work, or that Vicksburg's native opponent already knows how to conduct a campaign.

Create a small test fixture: a defended road/rail objective, a legal bypass, two separated Federal commands, a reserve and a supply interruption. Compare stock AI against one bounded Harmony objective/priority patch. Require observable change in concentration or route choice, preservation of native legality/fog and no stall. Repeat with different deployments and seeds. Log decisions and actual moves, not only victory.

If this succeeds, apply persistent army-level objectives (concentrate, pressure, turn, exploit, secure communications, recover, invest or withdraw) through supported native hooks. Keep AI knowledge side-specific; no use of hidden player coordinates. Preserve coherent Thomas/McPherson/Schofield tasking if the engine allows it. Confederate AI must be able to delay, withdraw and defend communications. If no safe hook exists, retain native AI with carefully designed objectives and scenario conditions, disclose the limitation and do not certify strategic AI merely because the patch compiles.

## 7. Victory and campaign result

Native Atlanta control and deadline are the initial executable baseline. Confirm that stock all-objective early termination does not preempt the intended campaign. A short supplemental end-of-campaign report should distinguish city control, field-army preservation, usable communications, operational objectives and time. A 35/25/20/15/5 weighting was proposed in the earlier design, but is not approved balance or a requirement to implement a new victory engine. Use source-backed military objectives and playtesting to calibrate. No mandatory historical loss, command removal or surrender date.

## 8. Ordered delivery and acceptance gates

| Gate | Deliverable and evidence |
| --- | --- |
| G0 — preserve baseline | Pin current survey and source data; review exact previous builds, archive and asset provenance. Native performance trial on 8,040 hexes, report client version, hardware, zoom and frame rate. |
| G1 — native geography | Complete registered roads, bridges, rails and movement classes; compile both sides. Prove legal and blocked crossings, a route around Dalton via Snake Creek Gap, railroad continuity and alternate routes. |
| G2 — first playable campaign | Historically dated division roster, native objectives, real orders, no purchases/research; both sides start, move and fight. Play Dalton–Resaca from the complete map rather than a separate scenario. |
| G3 — visual polish | Continuous terrain, period settlements and counters, live screenshot set at three zooms; no unresolved keys, mismatched hitboxes, seam artifacts or excessive counter overlap. |
| G4 — logistics | Native audit and minimal needed extension; demonstrate route interruption, supply depletion, alternate supply, recovery, reinforcement retry and save/load. |
| G5 — AI | Controlled stock-versus-patch fixture first, then historical-style, aggressive and communications-focused Confederate defenses on full map; independent Federal decisions and no private information leaks. |
| G6 — campaign ending | Full May-to-result operator campaign and repeatable model/AI runs; different outcomes possible. Check balance, turn time and accumulated losses/supplies, both sides' victory evaluation and mid-operation reload. |
| G7 — release | One clean install ZIP, exact matching source and build instructions, HarmonyCore dependency/version, no-DLL fallback if viable, scoped DLLs, compatibility statement and actual Windows Steam evidence. |

Do not block G1/G2 on final artwork, speculative AI or politics. Do not promote the final package without actual client verification. Passing SDK or offline tests establishes only their tested scope.

## 9. Repository and collaboration

Work on existing `atlanta-gates-of-georgia` branch under `atlanta/`. Preserve `README.md` survey status and link this plan. Reuse the pinned Chickamauga/Vicksburg methods, not their scenario data or save files. Do not replace the other campaign builds. Keep one current Atlanta package and source, with old drafts explicitly marked. Avoid unrelated faction/mod conflicts and document installation order. Coordinate with developers working on counters and Union AI instead of duplicating their work.

Starting references:
- [Chickamauga and Vicksburg pinned repository baseline](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/3d9b5a91ff42ede499ec98f34c41bf54a3704332)
- [Vicksburg Continuous Ground](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/blob/3d9b5a91ff42ede499ec98f34c41bf54a3704332/vicksburg/CONTINUOUS-GROUND.md)
- [Union AI design workstream](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/codex/vicksburg-union-ai)
- [Official Harmony SDK reference used by existing conversions](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190)

**Immediate next work:** complete the registered transportation and crossing network, prove the full-size native map in Steam, reconstruct the May 7 roster, then play the Dalton–Resaca opening. Keep improving the painted map in parallel. The map should look special, and every important piece of its geography should matter to the player.

This document records a design handoff. It neither changes the map nor certifies an executable, AI, save format or finished release.
