# Hood Strikes North · Field Command release slate

**0.7 campaign candidate:** [Spring Hill: Keep the Pike Open](../../scenarios/hood-strikes-north/spring-hill/README.md) brings the Corps Clash battle-line rules to Spring Hill and preserves the two Columbia saves. The four starts are separate while carryover and Windows verification remain open.

**Release gate: no Hood Strikes North battle should be marked Field Command complete without working battle lines.** Bring across the Clash of Corps rules, not the Chickamauga roster, artwork, supply parks, or DLLs as-is. This is the release checklist, not evidence that these features already run in Hood Strikes North.

**Current candidate:** [Columbia 0.6 source, test evidence, and remaining gates](../../scenarios/hood-strikes-north/field-command/README.md). Both native starts now include the Clash line/pressure port. Reserve withdrawal and later battle activation remain open; Steam proof is still required.

## Required slate

| System | What the player gets | Gate in a Hood battle |
|---|---|---|
| Battle lines & facing | Readable front and lateral links for neighboring infantry in the same tactical command. Strong line in clean ink; worn link dashed brass; two worn neighbors visibly buckle. No line across an empty hex or between unrelated formations. Show enemy stress only when both counters are legitimately visible. | Connect two friendly brigades, rotate one, then leave a gap. The viable link updates immediately; fog never leaks the hidden link. |
| Cohesion and strain | Marching, fighting, and poor supply wear a formation down. Rest and relief can recover strain. Readiness changes fire effectiveness without repurposing fuel or morale. | Resolve a fight and compare fresh and worn fire, then rest one brigade. Save/reload retains strain exactly once. |
| Line pressure | Carry over the tested design: actual damaging bombardment adds strain, capped per round. A frontal hit into a buckled seam adds strain once per round. It does not erase woods, works, or HP by itself. | Zero-damage shots and previews change nothing. One worn link is weak; two linked worn brigades buckle. Record both visual and combat consequences. |
| Directional works, enfilade & repeated assaults | Works protect their front more than their rear; a supported flank differs from a straight repeat assault. Cover and firing arcs use the same direction on combat preview and resolution. | Compare front/rear at equal starting values and a second frontal assault. Explicitly tag Atlas works because their artwork names no longer identify them. |
| Command chain | Real OOB per scenario, command reach, out-of-command readout, Army HQ fallback, division colors, and clear links. A division/corps represented by one fighting counter is not an invisible HQ. | Move a superior or lose it; verify the displayed link and effect change together. Do not apply an artificial penalty for a superior not present in that scenario. |
| Supply & haul | Roads, rail, bridges, woods and rough ground change native haul. Command links are not supply routes. Keep Hood's native bridge actions and Field Orders. | Cut a crossing and verify that only real routes close. Reserve Ammunition debits the finite reserve once; no second ammo source may bypass that ledger. |
| Relief, reserves & reform | Rotate an eligible formation out, re-form it at a real wagon park, then return it via legal placement. No healing a destroyed unit or free ammo/refills masquerading as relief. | Withdraw, save/reload, wait, return once. Closed or captured park blocks relief. Any extra stores must come from the local ledger. |
| AI conduct | Move and fight with the same costs/readiness, prefer formed approaches and avoid repeatedly battering the front of strong works where an alternative exists. | Compare two legal approaches in a controlled native run; check march behavior with HQs, guns and infantry. |
| Field desk and fire cues | Selection reports formation, facing, strain and why a bonus or penalty applies. Keep readable counters and suppress duplicate or conflicting overlays. | Normal-zoom Steam captures of healthy, worn and buckled line; verify combat display and tools still work with Field Orders enabled. |

## Scope and proof

- **Columbia Atlas 0.5 baseline:** two native 46×33 starts, representative 19-counter roster; scouting, finite reserve ammunition, two native bridge actions, and the round-12 north-road objective. It did **not** include the Clash battlefield package.
- **Observed donor gate:** the Clash of Corps Preview 2 field DLL explicitly checks exact Clash scenario names, 16×19 board size and a matching named roster. It also expects Chickamauga wagon parks. Dropping that DLL into Columbia will not activate the slate.
- **Port order:** per-scenario OOB and board guard → line geometry, facing and strain → combat preview/resolution and line pressure → HQ/haul/AI → relief and field desk guardrails. Preserve the existing map and order ledger while integrating. Add Spring Hill and Franklin to the supported list only when each has its own OOB, wagon parks and live scenario proof.
- **No double patching:** one owner per damage modifier and per reserve transaction. Use a scenario-scoped store, prevent hidden information leaks, and do not alter other mods or editor/multiplayer play.
- **Required evidence before release:** source tests, mod compiled against pinned Hex of Steel references, both native starts inspected, then Steam start/turn/save/reload and normal-zoom before/after proof. A DLL sitting in a folder, an SDK build, or a line drawn as artwork is not a live pass.
