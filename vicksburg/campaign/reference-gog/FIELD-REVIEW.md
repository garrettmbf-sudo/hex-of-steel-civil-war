# Gates Field / AI / printed-counter reference audit

Read-only review, 2026-12-11. Archive DLLs were not installed or invoked; no Unity callbacks or saved objects were executed. `FieldInspect.exe` uses .NET Framework reflection-only loading to read identities, signatures, resources and IL. Its complete outputs are `field-il.txt` (8,420 lines), `counters-il.txt` (326 lines), and `current-game-field-api.txt`. No unresolved IL tokens remained after resolving framework assemblies before the game's Mono facades. This is implementation evidence, not a playtest or compatibility certification.

## Main finding: useful implementation, wrong roster for the packaged brigade campaign

`Gates.Field.dll` contains all eight advertised rule implementations. However, it is scoped to an older 45-formation operational OOB, not the newer brigade roster. This is a practical defect in the reference package and makes direct DLL reuse unsuitable.

The archive's first tactical scenario, recorded in `sample-0.json`, has 94 units. Only **3 of 94** match the Field OOB by key and country; these are accidental collisions, not the intended operational formations:

| Actual tactical unit | Field interprets it as | Consequence if hook runs |
|---|---|---|
| Union McCook's Brigade `[mccook]`, not cavalry | Old McCook cavalry, parent Thomas | Cavalry command reach and late cavalry march group; Thomas may be absent |
| Union Wood's Brigade `[wood]` | Old Wood division, parent Thomas | Wrong parent command; most other brigades ignored |
| Confederate Polk's Brigade `[polk]`, `IsCommander=false` | Old Polk corps headquarters, parent Johnston | Exempt from command penalty as a command; march ordering treats it as headquarters |

Evidence: `field-coverage.json`, `field-csv-key-matches.json`. CSV contains 340 rows, of which 49 match the 45 old OOB keys/countries: the 45 operational definitions plus four later brigade collisions (`williams`, `polk`, `wood`, `mccook`). CSV membership does not establish that an operational unit is present in a tactical map. Only the first scenario's coverage is quantified here; do not extrapolate a percentage to all maps without parsing their units.

`Board.Active()` checks single-player state, board presence and loaded tables. It does **not** check scenario name or dimensions. `UnitKey.Of()` requires a literal `GOG ` unit-name prefix, a final bracket key made only of lowercase letters, digits and hyphens, and an exact OOB entry. `FormationOf()` additionally rejects dead/reserve units and compares country exactly to the OOB side. Thus the DLL can arm and report success on the newer campaign while affecting almost none of its units, and giving wrong roles to the few colliding keys.

Combat and AI discipline require **both** attacker and defender to be known. Cohesion, command and haul require the affected unit to be known. March reorders the whole returned AI list once any known unit appears; unknown units retain their relative order but move behind known groups. Facing calibration can observe any unit while the board is active. The older claim that unrelated formations keep exactly the stock experience is therefore too broad: unknown units can indirectly influence known-unit enfilade and can be displaced in AI order.

## What is actually implemented

The following hooks and downstream rule calls are present in shipped IL and match the corresponding adapters and arithmetic in `hex-of-steel-civil-war/atlanta/field/Runtime` and `Rules`. This is a behavior-level source correspondence, not a claim of a byte-for-byte reproducible build.

| Feature | Shipped hook | Implemented behavior and limits |
|---|---|---|
| Directional works | Prefix/postfix `Unit.ApplyEntrenchmentDamageModifier(BattleContext)` and `ApplyTerrainDamageModifier(BattleContext)` | Measures the stock breakdown reduction, rescales it by defender facing, works grade, terrain and attacking arm; modifies FinalDamage and the native breakdown. No stock reduction means no invented reduction. Prepared terrain receives arc treatment only when its tile name contains `Works - ` or `Fieldworks -`; 70% is treated as constructed cover. Frontal multipliers 1.45/1.75/2; rear cover can fall to zero. Damage floor is 20% of pre-works damage, scale ceiling 2.6. These are tuning choices, not historical constants. |
| Flank/enfilade | Postfix `Unit.ApplyEncirclementDamageModifier(BattleContext)` | Adds damage after stock encirclement, records it in `othersBreakdown`. Arc damage rises to 1.6, combined cap 2. Adjacent hostile ground units off the defender's front increase the bonus, even if those adjacent units are outside the OOB. It counts off-front adjacent enemies, not unique fire directions or actual prior shots. Retaliation is skipped. |
| Repeated frontal assaults | Postfix `Unit.ApplyRepeatedAttacksDamageModifier(BattleContext)` | For known non-artillery attacks against entrenched/named works from the front, uses defender `AttackedAmountThisTurn + 1`, curves 1/1/.68/.48/.34/.25 and works-grade weights. Honors the player's repeated-attack switch. Does not replace artillery's native reduction. Current frontal attack is classified, but the defender's cumulative count is not a bespoke ledger of prior frontal infantry assaults. |
| Cohesion/strain | Prefix `Unit.NextTurn()`; postfix `ApplyMoraleDamageModifier(BattleContext)` | Updates separate strain 0–100 before native per-turn flags clear. Full marching +10, attack +12, attacked +7, supply below50 +10, bad weather +4. Quiet supplied rest sheds14, entrenched +6; bad-weather gain prevents rest that turn. Band damage factors 1/.93/.84/.74 affect outgoing and return fire. It never writes native Morale or HP. Uses native `moraleBreakdown`, so that tooltip slot conflates stock morale and new strain. |
| Assigned command | Postfix `Unit.ApplyCommanderDamageModifier(BattleContext)` | Multiplies damage after the stock commander step; four-hex reach, -.035 per excess hex, .70 floor; army fallback .93; no commander .78; cavalry +6 reach; engineer exemption. Native commander bonus still exists. Uses the immediate parent if present, otherwise nearest army commander of the side, not necessarily the formation's ancestral army. No courier delay, activation roll or order system. |
| Terrain/weather haul | Postfix `Tile.GetTileSuppliesPenalty(Unit)` and `UnitGO.GetSupplyRouteTilePenalty(Tile)` | Reweights native per-tile supply penalties for rail(.35), road(.70), terrain, bad-weather mud(1.35), bridge(1.20), unbridged water(14), clamped1–60. Applies to known units. Complex Supplies is optional and off as a requirement in shipped config. This is cost weighting, not a depot inventory, convoy or ammunition ledger. The two stock call paths need call-order verification before assuming no compound weighting. |
| AI march order | Postfix `AI.SortUnitsForBestStrategicPlayOrder(List<Unit>)` | Groups contact first, engineers, commands, divisions touching their parent/siblings, other divisions, artillery, cavalry, unknowns. Within known groups: healthier, less strained, then incoming list index. This acts only within the list passed by the engine; no cross-category play order is guaranteed. It does not calculate a common march destination, reserve lanes, schedule synchronized movement, maintain corps columns or prevent scattered choices. It is deterministic relative to stock input order; a source comment promising unit-ID ties is inaccurate. |
| AI assault discipline | Postfix `AI.GetAttackRiskRewardRatio(UnitGO,UnitGO)` | Rescales a nonnegative native attack desirability for known pairs against works: frontal grade multipliers .72/.50/.38; flank1.25, rear1.40; .01 minimum. Native negative rejection is preserved. It discourages frontal attacks relative to alternatives; it does not veto them or prove the AI will avoid earthworks. Native zero can become .01. |

Geometry lives in pure `HexGrid`/`Arc` rules. `FacingWatch` observes `UnitGO.RotateUnit(TileGO,TileGO)` and records enum-to-hex-face calibration; combat uses `Unit.FacingRotation`, not sprite rotation. Circular-map seam crossings are treated as unknown. This separation is worth preserving.

## Data, persistence and compatibility

The embedded `GatesOfGeorgia.Field.Rules` and `OrderOfBattle` resources are byte-identical to the archive's loose `field-rules.txt` / `order-of-battle.txt` and to the local runtime copies. SHA256: rules `c8ed89b1682a3ab4d703a0beb5dc870b8a466bf900c0fb74be7845f888d01056`; OOB `3622cfdeb617d04a3c688cbe5ffa346f46a949944a5713587cda984a3ec341d7`. Loose mod-folder tables override embedded copies; malformed present tables stop module loading. Strict parser and seam audits are reusable patterns.

Strain and facing use `GameData._modDataBag` string keys `gog.field.strain` / `gog.field.faces`, with a session-memory fallback when the bag is unavailable. Strain is keyed by numeric `Unit.ID`, and dead-unit keys are purged once per turn. A linked campaign must explicitly decide whether/how IDs survive map transitions and reset/deduplicate state. Matching an ID in a later map must not silently transfer a previous unit's fatigue. Rename namespaces, Harmony owner IDs and saved-state keys for a Vicksburg implementation. Also review write-failure fallback: `Write` can fall back to memory when a bag exists, while `Read` with a bag returns null after a missing bag value instead of consulting memory.

Field is assembly version1.0.0.0, MVID `49ec679e-4d3a-4f9e-8841-f1440899945c`; Counters version1.0.0.0, MVID `a31bf4c2-f867-4f4b-8237-f33fe8c22693`. Both reference Harmony2.4.1. Field uses the .NET Framework4 profile; Counters references netstandard2.1. Current installed `Assembly-CSharp` metadata contains the named combat, AI, supply, turn and rotation methods with the expected headline parameter/return signatures. This rules out the most obvious missing-method failure, not behavioral changes, Harmony conflicts, serialization compatibility or correct in-game activation.

SHA256 fingerprints: Field `203629763cca952f237d4977631bd7b4a0a1f9de30e43b4bb8917322b05dce6d`; Counters `c58304b8360c8cdab9c4bac3eec3f24963a6dc2d2cec630b64bef6f0fe853311`; installed `Assembly-CSharp.dll` `aef8b79cb3581e489335e14831757269dc69b18ea5a66089e17ac1801a31a32d`.

The `6 of 6 rules armed` line counts six implementation groups (combat, cohesion, command, haul, conduct, facing), not eight gameplay switches and not the number of correctly covered battlefield formations. It cannot establish correct roster coverage or balanced gameplay. The shipped document explicitly says **not one turn played**. Treat its tactical promises and commentary as design intent until observed.

## Shipped printed-counter DLL is narrower than nearby source

`Gates.Counters.dll` does **not** implement the broad `GOG ` filename guard in the old local `atlanta-campaign/grade/UprightCounters.cs` prefix. Shipped IL instead uses a last-priority (0) **postfix** on `UnitGO.SetUnitRotation()` and accepts only:

- exact scenario `GOG - Atlanta 1864 - Campaign Return Preview - Union` or `... - Confederate`;
- dimensions120×67;
- unit name beginning `GOG `;
- local non-PBEM, non-realtime, non-editor play and non-NATO art;
- unit not on a train or boat.

It resets the unit sprite's rotation to `Quaternion.identity`, tracks edited renderers, restores native rotation on unload, and does not set logical facing. This can preserve printed lettering when active, but proves no readability at game zoom. The numbered tactical scenario in sample-0 (108×72) cannot activate it. Full-package activation count should come from the native scenario inventory; do not claim these narrow guards cover the 814-map package merely because the DLL is present.

## Adaptation to linked Vicksburg brigade battles at150yd/hex

Use selected source concepts with a new Vicksburg adapter, not the Gates binaries. Prioritize directional works, transparent native breakdowns, strict rule validation and explicit formation identity; then evaluate one integrated fatigue/command/AI policy in the new scale.

- **Roster first:** every brigade, battery, engineer and headquarters needs a collision-free permanent identity and side. The present roles allow only army/corps as parent commands; there is no division-HQ or brigade role. Add the intended brigade→division→corps chain and preserve identities across campaign branches. Do not reuse display surnames as stable keys.
- **Retune scale and time:** original source explicitly assumes divisions, one day/turn, 2,000yd/hex and roughly5damage versus12HP. Four hexes meant8,000yd; at150yd it means600yd. Cavalry's extra six means900yd. Supply traverses ~13.3 times as many hexes for the same real distance. Neither copying constants nor blindly multiplying every range is sufficient. Set tactical turn duration, firing frontage, weapons ranges, movement, fatigue recovery and supply reach together. Revisit integer-HP rounding at brigade strengths.
- **Works geometry:** encode constructed cover explicitly (or a controlled Vicksburg naming table), check six facing directions through movement, attack, reload, saved game and linked transition, and test frontal/flank/rear on both sides. Existing board presentation rotates sprites/camera; the logical facing must stay independent.
- **AI:** march ordering is a cheap heuristic, not a new campaign AI. Integrate it into the existing Union-only controller with explicit battery/infantry/HQ order and readiness priorities. Compare against current controller in actual turns; a corps-wide plan still needs goals and terrain constraints. Do not enable new tactical behavior for the human CSA merely because a unit is in an OOB.

## Interaction with current Vicksburg modules

The five-DLL polish candidate has Rules, Fire, Desk, Siege and Atlas; the later dev candidate additionally has UnionAI. These comparisons use their available local sources and should be rechecked against the exact selected baseline binaries before implementation.

| Existing module | Interaction with adapted Field features |
|---|---|
| `Ana.VicksRules` | Already patches `ApplyCommanderDamageModifier` (assigned-HQ prefix, stock step skipped for scoped assault infantry) and `ApplyMoraleDamageModifier` (same-turn marching penalty postfix). Adding Field command/strain would compound damage penalties and reuse the same breakdown slots. Choose a replacement/integrated policy. It also gates valid supply sources and arrival events; haul does not replace those. |
| `Ana.VicksFire` | Battery LOS, range, ammo, transport and move-or-fire gates operate before damage; directional works cannot replace them. Preview, native attack and support must agree after the new damage rules. |
| `Ana.VicksDesk` | HUD, unit information, counter fitting and deadline outcome hooks remain independently scoped to the four old scenarios/dimensions. Native morale/general/other breakdown labels do not by themselves explain fatigue, assigned-HQ state or works facing. Reconcile player feedback and new geometry. |
| `Ana.VicksSiege` | Already manages depot outputs, route caps, supply recovery and `Unit.NextTurn` postfix. Field strain's NextTurn prefix reads supply before that recovery; deliberately choose timing. Haul changes costs beneath existing supply caps, making shortages harsher. Use one ledger and one campaign carry policy. |
| `Ana.VicksAtlas` | Already uses last-priority `SetUnitRotation` postfix plus `BoardRoll` to keep chits readable with the rotated board. Gates' identity rotation is the wrong visual transform and would be redundant/conflicting if retargeted. Preserve Atlas behavior and separately validate logical facing. |
| Additional `Ana.VicksUnionAI` | Already patches **both** attack desirability and strategic order at Priority.Last, plus movement goals. Gates march order would be overwritten/reordered; attack scaling could compound. Integrate into that controller with an explicit order rather than stacking another uncoordinated postfix. |

Required next evidence: exact selected baseline binary audit; full brigade roster coverage with no ambiguous keys; pure geometry and damage examples at150yd scale; single-HQ/fatigue/supply ownership; current-client arming observation; frontal versus flank gameplay comparisons; reload and linked-transition state checks; several complete Union AI turns showing useful concentration and no new assault paralysis. None of those gameplay claims is established by this reference review.
