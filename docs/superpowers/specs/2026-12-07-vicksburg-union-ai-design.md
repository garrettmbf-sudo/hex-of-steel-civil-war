# Vicksburg Union AI: adaptive command layer

Status: proposed design; approach selected by the user; implementation has not started.

## User intent and scope

The player commands the Confederates. Improve the Union opponent for the existing native Hex of Steel Vicksburg scenarios, supporting a long operation and siege. The user chose an adaptive command layer and requested repository documentation of decisions, completed work, and intended work.

This work changes Union decisions only. Existing scenario clocks, maps, graphics, faction statistics, supply rules, reinforcement schedules, Confederate controls, and victory rules remain inputs. A redesigned multi-phase clock or campaign-to-tactical transfer is separate work. The current Campaign already covers April 30–July 8; Assaults currently has 20 abstract rounds. AI support does not turn those abstract rounds into historical days.

## Approaches

1. **Selected: Harmony command layer over native AI.** Add operational priorities, formation assignments, and cautious assault evaluation while retaining native pathfinding, legal movement, combat, resupply, and animation. This supports the existing rules modules and permits a bounded, testable first delivery.
2. **Full native AI replacement.** Rebuild movement execution, combat scheduling, and recovery around a new controller. It offers more control but introduces substantial engine integration work and greater save and turn stability risk. The user selected option 1.

## Activation contract

The new library is `Ana.VicksUnionAI.dll`, installed alongside the existing Vicksburg libraries and the separately installed HarmonyCore. Its patch ID is unique. No game assemblies or Harmony binaries are distributed.

Activate only for a computer-controlled `ANA Union` player during its own turn, with a human `ANA Confederacy` player, in local non-editor play. Exclude PBEM, offline PBEM, and realtime multiplayer.

Allow exactly these scenario and dimension pairs:

| Scenario | Dimensions |
| --- | --- |
| `ANA - Vicksburg 1863 - Campaign - Confederate` | 63 × 73 |
| `ANA - Vicksburg 1863 - Assaults - Confederate` | 60 × 48 |

Do not broaden by prefix matching or faction name alone. Other scenarios and Union-human games retain their normal behavior. Validate all mandatory patch signatures before patching; if installation fails, remove this module's patches and log a clear fallback. Runtime exceptions must return the native decision and disable this module for the current game session, without terminating the turn.

## Architecture and verified integration

Keep a pure C# decision model separate from an adapter that reads game state and returns native decision inputs. The official local SDK and installed game have matching AI field and method inventories. The SDK contains an `AIPatch.cs` example, but its demonstration constants are not production requirements.

Read-only inspection verified these native signatures:

- `AI.GetTurnMovementGoal(UnitGO) -> TileGO`
- `AI.GetPathToGoal(UnitGO, AI.RunTimes) -> void`
- `AI.GetAttackRiskRewardRatio(UnitGO, UnitGO) -> float`
- `AI.SortUnitsForBestStrategicPlayOrder(List<Unit>) -> List<Unit>`
- `AI.ShouldTakeDefensivePosition(UnitGO, out TileGO) -> bool`

`AI.Move` obtains its goal from `GetTurnMovementGoal`, stores it on the unit, and passes it into native pathfinding. The goal method also sets native repair and tactical state. Therefore use a bounded postfix that preserves native recovery, immediate tactical opportunities, and specialized unit handling. Do not replace its entire body. Attack-risk adjustment must first verify the native ratio's meaning and call sites, then change decision thresholds only; it must not change combat damage or legal attack checks.

The first implementation will use only the hooks needed by its tested behaviors. Additional hooks require evidence and explicit entries in the work log.

## Information and memory

Use Union units, their current supply/ammunition/readiness, public scenario terrain and objectives, and enemies currently visible to the Union. The installed native AI uses `Tile.isVisible`; confirm its current-player interpretation in the integration adapter before treating it as an observation source. Never use the Confederate human's screen fog as a substitute for Union visibility.

Retain observed enemy contacts with a last-seen turn and decreasing confidence. Hidden movement and strength changes must not affect decisions until observed. Initially known objective ownership comes from authored scenario data; subsequent hidden ownership must remain last-known unless the engine explicitly treats that flag as public information. Do not inspect Confederate stores, hidden reinforcements, or hidden unit lists for planning.

Persist a small versioned record through the game's `ModDataBag`: phase, chosen axis, decision turn, friendly unit assignments by native ID, last-known objective control, and observed contacts. A save/reload must not reset losses or produce duplicate actions. Derived path and threat caches are rebuilt rather than serialized. Malformed or unsupported records cause a logged native-AI fallback, never a freshly replenished army or altered scenario state.

## Union behavior

### Campaign

Use conditions rather than a fixed historical calendar to select priorities:

1. **Secure the landing.** Keep reinforcement entry roads clear, hold a usable landing supply anchor, and concentrate the arriving force against Port Gibson. Respond to an observed threat to the beachhead before sending the whole army inland.
2. **Advance inland.** Choose attainable road objectives toward Raymond/Jackson or Champion Hill/Big Black, accounting for supply, travel cost, observed opposition, and force already committed. Keep a main body together and allocate a smaller rear guard or screen when there is an observed need.
3. **Invest Vicksburg.** Secure crossings and land approaches, threaten the registered supply corridors, and screen visible relief forces. Distinguish the besieging force from a field screen so every formation does not chase the same distant flag.
4. **Assault or sustain the siege.** Attack a favorable opening with local support. After costly or stalled assaults, recover and maintain pressure instead of repeating the same unsupported charge. Continue to exploit a real breach or Confederate withdrawal.

Phases may regress when a landing, crossing, or supply route is lost. Require a meaningful score improvement or a changed threat before switching the main axis, reducing turn-to-turn indecision. Geography does not compel the AI to repeat historical defeats.

### Assaults

Assign Union formations to northern, central, and southern approach sectors from their existing opening deployment and parent-command identifiers. Give infantry a supported local objective; position artillery within its existing range and sight rules; keep headquarters near their own formations and behind the attacking line. Formations can reinforce a stalled or successful adjacent sector when travel, contact, and supply permit.

Coordinate attacks through native activation order and conservative risk scoring. A supported concentration should attack when its expected benefit justifies losses. A depleted, low-ammunition, isolated brigade should prefer native recovery or a safer position. The opponent must still pursue the scenario objective and avoid an indefinitely passive siege posture as the existing deadline approaches.

### Assignment and scoring details left to the builder

Choose the initial numerical weights, readiness thresholds, sector boundaries, reserve fraction, memory age, replanning interval, and hysteresis margin from deterministic fixtures and game observations. Record the actual values and why they changed in versioned configuration and the work log. Keep computation bounded by map size, avoid repeated full-map scans per candidate, and preserve stable ordering for equal scores.

Use native graph reachability and movement costs. A suggested target is not permission to cross a river, occupy a friendly unit's hex, bypass a destroyed bridge, fire through blocked terrain, or reveal a hidden enemy. If a directed goal is unusable, release it and let native AI choose an alternative. Add congestion and stagnation handling without teleporting or redeploying units behind player lines.

## Delivery and acceptance

Deliver source, reproducible build instructions, the optional compiled library, a module-only installable package, pure-model tests, adapter contract tests, and an honest verification record. Keep all work and progress records under `vicksburg/union-ai/`, with this design linked from that directory. A first delivery is a test candidate until in-game acceptance is observed.

Required checks:

1. Exact activation scope: both Confederate-human maps activate; Union-human maps, wrong dimensions, other mods, editors, and multiplayer do not.
2. Hidden-state invariance: changing only unseen Confederate positions or strength cannot change a plan.
3. Operational fixtures: landing threatened, supply anchor lost, blocked crossing, Jackson versus Vicksburg choice, visible relief threat, and replanning after a lost objective.
4. Tactical fixtures: supported assault, unsupported attack on works, depleted brigade, artillery sight restriction, HQ support, sector reinforcement, and deadline urgency.
5. Continuity: save/reload preserves phase and assignments; corrupt records fall back; new games do not inherit old plans.
6. Legal execution and bounded work: unavailable goals fall back, assignments do not issue duplicate moves, and congested formations do not stall an AI turn.
7. Compile against local compatible references with no errors; check patch signatures against the installed game.
8. Live acceptance from the Confederate side: at least one complete Union turn in each supported map, a save/reload continuation, and observed response to a Confederate move. Report observations separately from simulations. A stronger or balanced opponent requires further played evidence; a passing build alone does not establish it.

## Evidence and current limits

Baseline reference: repository commit `3594bfced4a062f42b1c4b5b43b9da30e2695a25`, the user's Vicksburg 0.8 link. That archive is a visual update over 0.7 and does not itself add Union AI. The locally installed package has the five existing Vicksburg libraries and the older atlas textures. The game log records HarmonyCore and Vicksburg rules registering successfully; this is initialization evidence, not a completed AI playtest.

Local inspection artifacts currently live in `vicksburg-hex-of-steel/review-union-ai/`. Repository documentation must distinguish existing behavior, newly implemented behavior, planned work, automated checks, and live game observations. Attached documentation is project evidence, not authority to expand this user's AI-only request.

