# Vicksburg: Field Command integration and campaign handoff plan

Status: implementation plan accepted for development scope by the user's request; runtime integration is **not implemented or installed**. Offline source probes exist in the preceding reference review. Map and battle selection remain open.

## Target behavior

The human commands Confederate forces. The Union uses an adaptive command layer that concentrates formations, brings guns and support into position, maintains a reserve, probes alternatives to costly frontal attacks, and reacts to information it can legitimately observe. Native Hex of Steel executes movement, pathfinding, attacks, recovery, supply and scenario transitions. Any added Civil War rule must have a defined native hook, visible effect and test evidence.

Reuse the pinned Atlanta Field Command source at 08f380555d6daffabcd2a7cbb462f93f192f1b15 as a reference, not its operational configuration or a second DLL stack. See [source review](FIELD-COMMAND-REFERENCE-REVIEW.md). Integrate selected ideas into one Vicksburg-owned adapter with unique namespaces, patch IDs and saved-data keys.

The first delivery is Union AI plus reliable state and diagnostics. Shared combat changes are a separate, disabled-by-default experiment until calibrated. Confederate player control remains native. Do not add a Confederate AI command layer.

## Implementation sequence and concrete deliverables

### 1. Establish a current-game compatibility baseline

Deliver: build manifest, native-hook inventory and patch ownership table.

- Record installed Assembly-CSharp and HarmonyCore hashes, game version when available, source revision, build profile and all candidate DLL hashes. Compile against current installed references, not the older bundled SDK.
- Inventory installed Vicksburg Rules/Fire/Desk/Siege/Atlas hooks and the unfinished dev-round2 Union adapter. Identify which are retained, replaced or excluded for the new standalone-battle package.
- Validate each method's declaring type, overload, return type and argument types. Check patch ownership/order on overlapping methods.
- Use a separate campaign prototype mod and explicit scenario manifest. Require matching campaign/scenario ID, supported version, human Confederate player and computer Union player. Exclude editor, PBEM and realtime multiplayer.
- A load message should name the actual scenario/profile and matched roster count, plus active or disabled systems. Hook counts alone do not establish roster coverage.

Done when: a minimal scoped adapter loads on the installed build, unloads cleanly, and leaves an unrelated scenario untouched. A missing hook disables its dependent feature with a clear message.

### 2. Fix the reusable data and identity contracts

Deliver: Vicksburg roster schema, profile parser, permanent keys, state codec and migration policy.

- Remove the embedded U+FEFF from the tactical proposal in a Vicksburg-owned derivative. Normalize allowed leading text markers before parsing; reject malformed lines, duplicate/unknown settings, non-finite numbers and invalid curves. Include the exact offending key/line in diagnostics.
- Define command radius as total hex reach in the Vicksburg profile, including a separate explicit cavalry total. Avoid ambiguous additive settings. The source proposal's 14 + 28 is 42; do not import that as 28.
- Add explicit brigade, division-HQ, corps-HQ, army-HQ and detachment roles where needed. Resolve valid superior chains, countries and permanent keys; report missing or duplicate authored keys. Do not infer identity from commander surnames.
- Preserve native numeric IDs for the engine, but use permanent formation keys for campaign state. Record split/merged formations explicitly if later maps require them.
- Version saved primitive records; bound size/counts and validate IDs/ranges. Keep scenario-local facing/observations separate from campaign-wide losses, fatigue and choices.
- Missing or corrupt campaign state must produce a visible recovery decision or restore a known valid checkpoint; never silently reset losses or masquerade as persistent state using memory-only fallback. Optional AI assistance may fall back to native AI with a diagnostic.

Done when: profile regression probes pass, renaming a display label preserves identity, and state survives save/reload plus a fixture that changes native unit IDs.

### 3. Build one coordinated Union decision and execution layer

Deliver: pure planner and narrow adapter, replacing duplicate AI policies.

| Native entry point | Single Vicksburg responsibility |
| --- | --- |
| AI.GetTurnMovementGoal | Give native AI a reachable sector/objective assignment while preserving necessary recovery and immediate tactical opportunities. |
| AI.SortUnitsForBestStrategicPlayOrder | Coordinate turn execution by task and contact; avoid separate competing sorters. |
| AI.GetAttackRiskRewardRatio | Apply one bounded assault policy consistent with native refusal and the selected combat profile. |

Planner behavior:
- Observe friendly forces, authored public geography/objectives, and Union-confirmed enemies. Verify owner-specific visibility against the installed engine before using a shared tile visibility flag. Hidden Confederate movement must not change the plan.
- Persist sector assignments with hysteresis. Use assemble, prepare, attack, exploit and recover states; changing state requires explicit observations/conditions, not a random turn-by-turn shuffle.
- Allocate main effort, support and reserve from actual available formations. Keep a supporting task for guns and HQ rather than sending every unit onto the same objective.
- Order units according to the current task. Contact and urgent recovery retain priority; guns may prepare an assault before infantry commits, while engineers/HQ may lead a march when safe. Do not import either source's fixed ordering as universally correct.
- Reject unreachable assignments using native route information or verified native reachability. Handle occupied goals and congestion; after bounded lack of progress, choose another route/sector or recover.
- Penalize unsupported frontal attacks on prepared positions; prefer feasible alternate approaches. Preserve negative native attack refusals and do not generate extra movement or attacks. Deadline urgency must be bounded so it does not dissolve all judgment.
- Explain major Union plan changes in an optional developer log without exposing hidden Confederate information to the planner.

Done when: supported-assault, unsupported-assault, blocked-route, threatened-flank, depleted-unit, deadline and hidden-state-invariance fixtures pass; a full live phase shows legal movement and continued activity. Automated scores alone are not evidence of stronger play.

### 4. Adapt optional Field Command combat features in isolation

Deliver: independently switchable prototype profile and before/after evidence.

- Start with command reach; then strain; then directional works/flank/assault. Keep additional haul penalties off until native supply and campaign stores have a single agreed accounting path.
- Measure distance at the actual map scale. At 150 yards, a mile is about 12 hexes; that is a conversion reference, not a chosen radius. Turn duration and attack frequency govern fatigue, not geometric scaling.
- Resolve fixed earthwork orientation separately from unit facing. A defender rotating should not automatically rotate a historical redoubt unless that is an explicit tested design.
- Preserve natural cover all around; directional treatment applies only to the declared constructed share.
- Test six adjacent directions, front/corner/rear attacks, retaliation, repeated attacks, HQ absence and rest. Compare displayed damage with actual resolved results and integer rounding.
- Give each effect one owner in the damage pipeline. Retire/disable overlapping Vicksburg fire or siege effects in the prototype rather than multiplying them accidentally.
- Apply shared combat rules consistently to both armies if promoted. This does not authorize automating Confederate orders.

Done when: each enabled rule has a measured, understandable effect and no unit becomes effectively invulnerable or exhausted before reaching contact under the chosen scenario cadence. No universal numeric balance is claimed before maps exist.

### 5. Prove linked outcomes before expanding the battle roster

Deliver: two small disposable native test scenarios with a real transition and replay-safe campaign ledger.

These are integration fixtures, not a decision about the historical battle sequence.

Campaign record:
- schema/run ID, scenario and transition IDs, completed-outcome receipt;
- stable formation identities, surviving strength, destroyed units, guns where explicitly represented, leaders/reserves and relevant supplies;
- separate fatigue, elapsed campaign time, route/crossing control, selected decisions and Union state as appropriate.

Transition process:
1. Capture the completed battle result once and checkpoint it before leaving.
2. Determine eligible next scenarios/choices from the result, resources, time and earlier decisions.
3. Present available options using verified native campaign facilities. If native choices cannot express a required condition, implement a narrowly scoped transition hook and test it; do not promise unsupported dynamic menus.
4. Load the next authored scenario and reconcile both armies by permanent identity. Preserve losses; do not duplicate core units or regenerate destroyed brigades from the next map's starting roster.
5. Apply reinforcements, replacements and recovery explicitly and charge their resources/time once.
6. Mark the transition applied. Reloading/re-entering the transition must not grant another replacement, reroll hidden orders or reapply losses.

Use native core carryover where verified. Enemy army carryover and custom fields require explicit transfer checks; do not assume native human-core behavior handles them.

Done when: favorable, unfavorable and intermediate results lead to different eligible options; save/reload does not change a committed choice; repeated transition calls are idempotent; native ID changes do not lose fatigue or revive casualties. An early campaign end and a route that avoids the siege must both be representable.

### 6. Package and install a testable historical opening

Deliver: first selected battle plus native campaign links, changelog, backup/rollback manifest and installation verification.

Return to historical map selection only after this plan is recorded. Choose a small linked set together with the user; use approximately 150-yard hexes and brigade elements where the historical forces support them, with honest detachment exceptions. Every branch must describe the trigger, player choice, next scenario and carried consequences.

Build map art and native terrain/objectives from a shared feature dataset. Check passable creeks versus true water barriers, alternate routes, roads/rails, named objectives, orientation and counter readability independently of the command adapter.

Acceptance: current-game compilation; data read-back; visual inspection; complete Union AI phase; save/reload; actual next-battle transition; supported native victory/deadline behavior; install alongside existing content with backups and hash read-back while the game is closed. Report separately what passed offline, what was observed live and what remains a player balance test.

## Immediate next work and boundaries

Next implementation work begins with phases 1–3 and the two-scenario transfer fixture; optional shared combat tuning follows the chosen map/clock. We can now return to proposing the historical linked battle set without treating unbuilt code or a tentative opening-battle choice as final.

No fixes have been applied to the user's Atlanta repository, installed Vicksburg DLLs or game files by this planning change. The prior parser/radius findings remain confirmed source issues, with the corrective design specified above.
