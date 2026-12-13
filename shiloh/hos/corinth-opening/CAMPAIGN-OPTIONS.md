# A focused Road to Shiloh

Design ideas only; none is an implemented campaign menu yet. Human Confederate command, Union AI, native Hex of Steel actions and rules.

## Suggested map structure

1. **Corinth: the army departs — April 3.** This delivered terrain crop supports assembly, route and march-order decisions. Use a short orders/interlude presentation rather than make the player march unopposed for hundreds of tactical turns. No invented Union attack on Corinth.
2. **Monterey / Pea Ridge approach — April 4–5.** A separate tight route/junction crop once the local survey is registered. Decide how to recover a delayed column, bring up guns and retain support. Much of the march can remain an interlude; add tactical play only where decisions justify it.
3. **Forward assembly and picket contact — late April 5 / dawn April 6.** Distinguish the historical reconnaissance and morning opening from hypothetical earlier contact. Starting positions and available brigades depend on the march, not a reset roster.
4. **Shiloh Church and the forward camps — April 6 morning.** A brigade-scale combat map around the actual fields, ravines and roads. About 150 yards/hex, with 125 considered for a deliberately tighter sector only after registration/range tuning.
5. **Midday choice of effort.** The central battlefield or an eastern pressure sector, with finite supporting guns and reserves allocated once. Simultaneous sectors cannot reuse or heal the same brigade.
6. **Landing pressure, consolidation or withdrawal.** The next map follows actual controlled routes, army condition and Union reinforcement timing. April 7 is available when the armies and timeline support it; a costly historical-style second day is not compulsory on every branch.

These are proposed sectors/phases, not claims of separate historical named battles at every point. The shared historical master provides crops; unit losses and routes persist between them.

## Decisions worth making

- **March order:** which formations lead, where the guns travel and which brigade remains a reserve. Consequence: readiness and arrival sequence at the next tactical opening.
- **Road allocation:** concentrate on one route or use an alternate column route. Consequence: congestion and support distance, with honest travel time. No instant formation transfer between maps.
- **Press on or recover:** time gained against fatigue, cohesion and delayed artillery. Consequence: earlier contact with a less coherent force, or a later but better-supported attack.
- **Surprise and warning:** visible reconnaissance/picket outcomes affect the Union's alert and deployment state. Persist the chosen opponent state; reloading cannot reroll it. The Union planner uses information it can legitimately know.
- **Commit or preserve reserves:** support an actual opening, seek a flank or retain an organized force for later. Consequence: the next sector contains the troops actually available, with spent ammunition and casualties retained.

An offensive plan can fail locally without forcing an immediate campaign defeat. A nominal victory with exhausted brigades can also leave worse choices than an orderly withdrawal. Destination maps and state transfer must be implemented before options are presented as playable.

## Counter and AI direction

Keep one stable identity per formation across maps. Use authentic brigades, separate HQ/gun support where HoS supports them, and explicit smaller detachments for pickets rather than invented brigades. Strengths and arrival estimates in the attached browser campaign are research leads, not automatically accepted native values.

Future counters should match the restrained paper/ink map: readable unit name, clear side color, brigade identity and hierarchy. Text must be drawn in a layer that never flips with facing. No counters are deployed or claimed finished in the terrain study.

Union AI should concentrate around real threats, protect support and routes, recover when needed and counterattack credible openings. Adapt Field Command's useful native hooks after checking their installed-game signatures and overlap; do not import another engine's combat, movement or campaign formulas.
