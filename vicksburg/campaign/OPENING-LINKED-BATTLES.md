# Opening linked battle set: northern approach to Chickasaw

Status: design proposal, not installed maps or working campaign links. This follows FIELD-COMMAND-INTEGRATION-PLAN.md. Human Confederate command; Union AI throughout.

This recommendation updates the earlier Chickasaw-first proposal: for a fuller chronological campaign, make Coffeeville the opening playable engagement, with earlier November movements in the briefing. This is not a claim to depict every preceding skirmish or the separate spring/summer 1862 operations. Chickasaw remains the first direct attack on Vicksburg in this winter campaign.

## Historical anchors

- NPS dates Grant's overland campaign opening to November 1862: [park foundation overview](https://www.nps.gov/vick/learn/management/foundation-document-overview.htm).
- Coffeeville, December 5: Tilghman's report describes an afternoon encounter with pursuing Union forces, Confederate infantry/artillery action and a return to the position near Coffeeville. Use the report rather than treating the entire retreat as a continuous tactical map: [report transcription on the local history site](https://www.coffeevillescrapbook.com/civil-war). Exact strength/deployment need the official-record source checked during authoring.
- Holly Springs, December 20: Van Dorn's three cavalry brigades struck separated Union concentrations around camps, town and depot. The destroyed depot helped undermine Grant's overland effort; Sherman had departed Memphis the same day. The raiding command continued north afterward, not directly to Chickasaw: [Matt Atkinson, Mississippi Encyclopedia](https://mississippiencyclopedia.org/entries/van-dorns-raid/).
- Chickasaw opening, December 27: Pemberton identifies the forward detachment as 17th Louisiana, two companies of 46th Mississippi and a section of Wofford's battery under Withers; Vaughn, Gregg and Barton arrived evening/night and were in position before dawn December 28. See [Official Records p.666](https://www.civilwar.com/battles/920-official-record/series/volume/campaign/corinth-part-i/171879-666-series-i-volume-xvii-i-serial-24-corinth-part-i.html) and the existing opening research notes.
- December 28 approach fighting and December 29 assault form the next historical phases: [NPS Chickasaw account](https://home.nps.gov/articles/000/lessons-learned-at-chickasaw-bayou.htm). The [LOC retrospective map](https://www.loc.gov/item/99447411/) helps register the 28–29 battlefield, but is not an exact December 27 deployment map.

All dimensions, clocks, choices, alternate actions and gameplay consequences below are design proposals.

## Five initial playable scenarios

Approximate footprints assume 150 yards between neighboring hex centers, north-up, with the native staggered-column geometry. Edge crops and parity mean these are planning estimates, not surveyed boundaries. Final bounds follow registered roads, channels and maneuver routes. The proposed 10-minute tactical turn is a design convention pending verification of the native clock/UI adapter.

| ID | Battle/phase | Scale | Target native grid | Approximate footprint | Initial duration target |
| --- | --- | ---: | ---: | --- | --- |
| V01 | Coffeeville — Check the Pursuit, Dec 5 | 150 yd | 40 × 32 | 3.0 × 2.7 miles | 18–24 turns |
| V02 | Holly Springs — Break the Supply Base, Dec 20 | 150 yd | 36 × 32 | 2.7 × 2.7 miles | 18–24 turns, plus bounded destruction/escape interlude |
| V03 | Chickasaw — The Forward Screen, Dec 27 | 150 yd | 40 × 36 | 3.0 × 3.1 miles | 24 turns |
| V04 | Chickasaw — Hold the Passages, Dec 28 | 150 yd | 48 × 40 | 3.5 × 3.4 miles | 36–42 turns |
| V05 | Chickasaw Bluffs — The Assault, Dec 29 | 150 yd | 48 × 36 | 3.5 × 3.1 miles | 30–36 turns |

These five use three geographic builds: Coffeeville, Holly Springs, and a shared Chickasaw master with phase-specific crops. Do not include vast landing water, empty countryside or travel between fronts just to enlarge the maps.

### V01: Coffeeville — Check the Pursuit

Tactical purpose: Confederate infantry and guns turn on a pursuing Union cavalry advance. Include the approach road, wooded ambush area, deployment flanks, town-side rear connection and a usable withdrawal exit. Keep maneuver room on both flanks so this is not a road corridor puzzle.

Player choices: stop the pursuers and disengage; commit a reserve to a larger counterstroke; or withdraw before accepting a costly close fight. Pursuit beyond a secured delay costs strength and time without automatic strategic rewards.

Union AI: identify the blocking force, probe its flanks, support the advance and avoid feeding isolated units into an exposed ambush. It must also be capable of breaking off an unfavorable pursuit.

Carry facts: units/guns preserved, delay achieved, northern-route security and any reserve commitment. Record actual outcomes, not only win/loss.

Next: regional orders interlude. Holly Springs remains geographically separate and is not unlocked simply by winning a flag. A poor Coffeeville result can require a covering commitment or delay the raid. Any substantial change to the historical timetable is an alternate branch with dated travel and competing commitments, not an automatic reinforcement penalty at Chickasaw.

### V02: Holly Springs — Break the Supply Base

Tactical purpose: a concentrated cavalry raid against separated Union defenses. Include the depot, relevant town approaches, square/camp areas and at least two plausible withdrawal corridors after registration. Small Union garrison elements are explicit exceptions to brigade-sized counters.

Player choices: maximize depot destruction; spend limited time securing movable supplies; or leave early with the cavalry intact. Heavy depot destruction and a large captured supply haul cannot both be awarded for the same stock. Capturing an objective alone does not destroy its stores.

Union AI: rally surviving defenders, protect or evacuate reachable supplies and contest routes using only forces actually present or historically justified arrivals. No invented relief wave solely to extend a short historical fight.

Carry facts: destruction by depot component, limited portable haul, elapsed raid time, cavalry condition and escape. Avoid a fictional all-day firefight: use a finite combat window followed by a bounded campaign action for secured demolition.

Branches: severe disruption reduces sustained northern pressure after a plausible delay; partial disruption preserves more Union options; failure leaves the northern threat credible. None guarantees Sherman's result. The raid roster stays on its own front; it does not become free Chickasaw cavalry.

### V03: Chickasaw — The Forward Screen

Tactical purpose: Withers buys time around the plantation approaches and wooded bayou screen. Include Mrs. Lake's approach, the fallback woods, verified channel crossings and the connection toward the defended passages. Objective labels combine historical place names with clear task descriptions.

Player choices: hold the outer screen; trade ground for preserved troops; or commit scarce local support to deny a particularly dangerous approach.

Union AI: advance under support, establish a crossing/approach foothold and secure usable ground before pressing farther. It should recognize a controlled Confederate withdrawal and keep contact without automatically throwing every brigade into the same choke point.

Carry facts: which approaches are open, screen survivors, ammunition expenditure and the time bought. A successful delay can concede the plantation. Define a decisive breakthrough as actual control of usable exits with an able Union force, not one expendable counter briefly touching a flag.

Branches: an intact defense leads to a more favorable V04 deployment; an orderly fallback yields a tighter V04 opening; a dangerous foothold may unlock a local counterattack variant on the same master before the next main phase. That counterattack is explicitly hypothetical.

### V04: Chickasaw — Hold the Passages

Tactical purpose: multiple plausible avenues toward the bluff defenses. Include only verified passages across slough/lake obstacles, their supporting works, approach ground and routes for reserves to shift behind the line.

Player choices: strengthen the apparent main threat; keep reserves central; or attempt to contain a foothold while defending other passages. Allocating one reserve to two sectors is prohibited.

Union AI: choose a main effort from visible resistance, prepare it with guns, fix other sectors and switch when the route or resistance changes. The choice is persisted; reloading does not redraw the plan.

Carry facts: crossing control, foothold size/location, works readiness, surviving guns and fatigue for both sides. Overnight rest/rearm is bounded and recorded.

Branches: held passages lead to V05's historical-style assault opening; a Union foothold produces a distinct V05 containment opening; a genuine bluff breakthrough can move to an alternate inner-defense/evacuation decision instead. Do not force the historical assault onto a position already lost.

### V05: Chickasaw Bluffs — The Assault

Tactical purpose: defend the decisive works and routes with troops and preparation actually carried from V03–V04. Retain space for supporting batteries, a limited lateral maneuver and a Confederate reserve response.

Player choices: hold the main line; conduct a bounded counterattack against an exposed foothold; or withdraw toward an inner position while routes remain available.

Union AI: execute a prepared effort, feed reserves only when an opening warrants it, and consolidate gains. An isolated probe reaching the crest is not a strategic victory. Frontal rejection should lead to reappraisal or disengagement rather than endless suicidal attacks or permanent inactivity.

Carry facts: defensible line retained/lost, surviving army, useful Union footholds and accessible routes. A Confederate victory preserves Vicksburg for this operation; it does not end the entire campaign automatically.

## Branch structure

Historical reference route:
V01 -> northern orders -> V02 -> regional transfer/time interlude -> V03 -> V04 -> V05 -> winter operations.

Conditional routes:
- Before V02: delay/curtail the raid if covering requirements or unavailable cavalry make the planned operation infeasible.
- After V03/V04: local containment counterattack only if a foothold exists and sufficient reserve strength and route access remain.
- After V05: repulsed Union -> later operations; contained foothold -> continued local fighting; lost bluffs with army/route intact -> hypothetical inner defense or evacuation; decisive Union success without viable Confederate resistance -> early campaign ending.
- If northern disruption fails, do not silently terminate Grant's northern threat. An authored northern-pressure continuation must exist before exposing a choice to fight it; otherwise state that the branch is unfinished in the development build.

The initial production scope is five historical scenarios and a small number of alternate opening variants. A conditional next-battle menu entry is enabled only after its destination and state reconciliation are implemented and tested. The full campaign need not visit every scenario or reach the siege.

## Campaign state and fair choices

Keep separate North Mississippi, raiding, and Vicksburg formation pools. Specific transferred formations retain identity, strength and travel time. Regional supply disruption changes the affected army's logistics, not everyone's ammunition by an arbitrary universal percentage.

Each choice briefing states known cost, prerequisites, what remains uncertain and what objective it prioritizes. Outcomes can differ for two players with the same latest victory label because earlier losses, available reserves, destroyed stores and routes still differ.

Persist actual field outcomes and committed player decisions exactly once. Scenario variants change deployments, usable objectives, arrivals and forces from those facts. Never heal an army by reloading the next historical roster.

## Next development step

Implement the compatibility/identity/Union-AI foundation and disposable two-map transition proof specified in FIELD-COMMAND-INTEGRATION-PLAN.md. Research and register Coffeeville as the proposed first production map while preserving the existing Chickasaw research for V03. All five proposed maps are pending; none has been built or installed by this design commit.
