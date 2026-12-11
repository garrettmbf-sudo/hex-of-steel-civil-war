# Vicksburg linked tactical campaign — discussion proposal

Status: proposed sequence and scales, not implemented scenarios. Human Confederate command; Union AI. Prepared 11 December 2026. This replaces the single operational board as the intended campaign presentation, with individual brigade-scale battles and persistent consequences.

**User requirement:** events and decisions must matter across the entire campaign. Each battle's actual results change the options available for the next operation and the conditions within its next battle. The campaign may never reach a siege. The historical battle list below is a reference route, not a mandatory itinerary.

**Engine-first requirement:** this is a Hex of Steel campaign. Only native HoS rules and deliberate, verified extensions of those rules define gameplay. Historical geography and orders of battle are source material. Other games' movement, stacking, time scales, victory grades, combat formulas, campaign matrices and AI probabilities are not requirements to reproduce. Reuse Atlanta's working HoS patterns after adapting and testing them for Vicksburg; do not preserve an imported rule merely because it existed in a previous engine.

The supplied Gates of Georgia archive has now been reviewed as a concrete HoS reference. See `vicksburg/campaign/ATLANTA-REFERENCE-REVIEW.md` and its supporting evidence. Reuse native choice links, hidden opposing-order variants and keyed human-core reconciliation, while extending the campaign ledger and correcting scope, roster and scale assumptions. Shipped archive behavior and newer nearby source are explicitly distinguished; no archive module has been installed into Vicksburg by this review.

## Opening and scope

Open the main campaign at Chickasaw Bayou, December 26–29, 1862, the first major engagement of the conventional Vicksburg campaign. Port Gibson, May 1, 1863, opens Grant's successful inland offensive but omits the earlier failed approaches. Earlier northern operations, including Coffeeville (December 5) and Holly Springs (December 20), are suitable optional prologue chapters. Do not call them the earliest military activity anywhere around Vicksburg: skirmishes and the 1862 naval operations predate them.

Recommended package: historical battle sequence with branching opening states and genuine alternate endings. Victory should alter the campaign; defeat should sometimes permit an effective withdrawal and continued resistance. Not every historical map appears on every branch.

## Scale and representation

- Default 150 yards/hex. Use 125 for detailed assault/siege sectors. Proposed windows below are approximate ground extents, not surveyed boundaries or final hex counts.
- Primary infantry/cavalry counters are brigades; artillery and HQ remain separate support elements. Small specialist detachments are exceptions with explicit roles. Do not invent brigades to increase a small battle's counter count.
- Initial field-battle clock proposal: 10 minutes/turn, with separate dated phases for multi-day fighting. Night recovery, march delay and long siege intervals need bounded campaign interludes.
- Recalculate weapon ranges, movement, sight and reinforcement travel whenever scale changes. Rebuild geography from registered sources; do not enlarge the existing operational texture.

## Proposed main spine and connected chapters

| Chapter | Historical date | Yards/hex | Initial ground window | Detailed scope / possible split |
|---|---|---:|---|---|
| Chickasaw Bayou: gaining the approaches | Dec 26–28, 1862 | 150 | 5×4 miles | Landings/approaches, bayous, crossings and advance toward Walnut Hills; two playable phases plus landing briefing. |
| Chickasaw Bluffs: the main assault | Dec 29 | 150 | 4×3 miles | Concentrated Union attack, Confederate reserves, bluffs and withdrawal routes; use a crop of the same registered master. |
| Arkansas Post / Fort Hindman — connected side chapter | Jan 9–11, 1863 | 150 | 4×3 miles | River frontage, outer trenches, fort and retreat. A different Confederate command/roster. |
| Fort Pemberton — connected northern-approach chapter | Mar–early Apr | 150 | 3×3 miles | Fort, river bends, swamp and dry access. Selected historical attack phases, with interludes rather than weeks of empty tactical turns. |
| Snyder's Bluff diversion | Apr 29–May 1 | 150 | 4×3 miles | Distinguish a demonstration from a real breakthrough; Confederate reserve commitment affects the southern response. |
| Grand Gulf | Apr 29 | 150 | 3×3 miles | Fort Cobun, Fort Wade, river batteries and approach/landing possibilities. Naval actions require a verified implementation. This and Snyder's Bluff overlap in time. |
| Port Gibson: opening fight | May 1 | 150 | 5×4 miles | Bruinsburg/Rodney-road approaches, ravines, plantations and Confederate road blocks. |
| Port Gibson: turning the position | May 1, later | 150 | 4×3 miles | Reinforcements, flank pressure, rear guard and withdrawal crossings. Same master terrain; persistent results. |
| Raymond | May 12 | 150 | 3×3 miles | Fourteenmile Creek, bridge/road, wooded approaches, Gregg's attack and retreat. Tight map and a small authentic roster. |
| Jackson | May 14 | 150 | 5×4 miles | Western/southwestern approaches, railroad, defensive works, city edge and northern evacuation corridor. |
| Champion Hill: deployment and attack | May 16 | 150 | 5×4 miles | Hill, approach roads, crossroads, wooded slopes and room for maneuver. |
| Champion Hill: counterattack and withdrawal | May 16, later | 150 | 4×4 miles | Bowen's counterattack, Baker's Creek crossings and access to the retreat routes. May stay one long scenario if that better preserves the battle. |
| Big Black River Bridge | May 17 | 150 | 3×3 miles | Bridgehead works, river/meander, rail bridge, escape capacity and demolition. Successful delay and evacuation can constitute Confederate success. |
| Stockade Redan / Graveyard Road | May 19 | 125 | 3×3 miles | First assault; ravines, approach road, redan and local reserves. |
| May 22 northern assault | May 22 | 125 | 3×3 miles | Stockade Redan and neighboring northern works. |
| May 22 central assault | May 22 | 125 | 3×3 miles | Jackson Road, Third Louisiana Redan, Great Redoubt and connected approaches; adjust crop after registration. |
| May 22 southern assault | May 22 | 125 | 3×3 miles | Railroad Redoubt, Second Texas Lunette and adjacent supporting works. |
| Siege sector operations | Late May–June | 125–150 | Selected 3×3-mile sectors | Explicitly authored representative tactical episodes, engineering and reserve decisions; do not invent historical named battles. |
| Third Louisiana Redan: mine and breach | June 25–26 | 125 | 2×2 miles | Wider Jackson Road sector, crater objective, supporting batteries, communication trenches and counterattack reserves. A brigade does not literally fit inside the crater. |
| Endgame | Early July | 150 for any field branch | Branch-dependent | Historical surrender, an explicitly hypothetical breakout, or an explicitly hypothetical relief battle and alternate ending. |

May 22 sector scenarios are simultaneous historical actions played sequentially by the player. Allocate formations/reserves before the first; aggregate outcomes afterward. Do not move the same brigade freely between them or heal losses between sector views.

The July 1 second mine had no following historical infantry assault. Represent that as a siege event unless an alternate decision creates a clearly labeled hypothetical attack.

## Optional extensions

| Battle | Date | Yards/hex | Proposed window / purpose |
|---|---|---:|---|
| Coffeeville | Dec 5, 1862 | 150 | 3×3 miles; northern approach, Confederate ambush and mounted pursuit. Prologue, not a claim to cover every earlier skirmish. |
| Holly Springs raid | Dec 20 | 150 | 3×3 miles; cavalry, depot destruction, timing and escape. Campaign supply disruption without a fictional direct transfer of the raiding force to Chickasaw. |
| Milliken's Bend | June 7, 1863 | 125 | 3×2 miles; distinct Louisiana command, levee fight and river support. A local victory does not automatically lift the siege. |
| Jackson after Vicksburg | July 10–17 | 150 | 5×4 miles; optional epilogue with Johnston's surviving army, not resurrected captured Vicksburg formations. |

## Branch examples and state

### Required transition model

`Observed battle results -> persistent campaign state -> eligible player choices and Union response -> next scenario and starting conditions`

Do not route solely on a victory/defeat label. Capture which objectives and exits were held, formations and guns saved/lost, stores evacuated or destroyed, bridges intact/demolished, prisoners, remaining fighting capacity and elapsed time. Record the player's selected orders and their costs. These facts remain relevant beyond the immediately following map.

Each campaign junction must specify:

- what happened and which verified state values were updated;
- which choices those facts unlock, block or make more expensive;
- what the player can know about each choice, including known costs and uncertainties;
- the time, movement, supply and force prerequisites for carrying it out;
- which Union responses are plausible using its own information;
- the next battle, its available forces, arrival schedule, supply, objective set and deployment;
- later consequences and alternate endings, including skipping historical battles entirely.

Illustrative choices, subject to detailed research and implementation:

| Situation | Possible Confederate choices | Lasting consequence |
|---|---|---|
| Port Gibson held long enough and the withdrawal route remains usable | Continue the delay, withdraw intact, or concentrate elsewhere | More time can be bought at the cost of losses; surviving units, ammunition and arrival times follow that decision. |
| Jackson threatened while an evacuation route remains open | Defend longer, evacuate stores and troops, or prioritize a junction with the field army | The city can be lost while preserving useful forces; leaving stores or bridges intact changes later operations. |
| Champion Hill won with a viable field army and open routes | Maintain field operations, seek a junction, or move to another defensible position | The siege route may be bypassed. A costly win may leave fewer viable options than an orderly withdrawal. |
| Big Black bridgehead failing but crossings still available | Rear-guard withdrawal, attempt to hold, or order demolition after evacuation | Bridge timing determines which troops/guns escape and what pursuit can follow. |
| Vicksburg invested but an external route or relief opportunity remains credible | Sustain the defense, attempt coordination with relief forces, or prepare a breakout | Earlier strength, stocks, route control and campaign timing constrain the available options. Relief and breakout branches are explicitly alternate history. |

These are conditional proposals, not guaranteed menu choices after every result. A lost route, insufficient transport, unavailable formation or exhausted supply can remove an option. Avoid presenting a choice whose next map or state transfer has not been implemented and tested.

### Carry-over and consistency rules

- Maintain one versioned campaign ledger and stable formation IDs across all branches and saves. A lost/captured formation cannot reappear because a later historical scenario's default roster includes it.
- Preserve strength, guns, ammunition, stores, fatigue/cohesion, leader changes, prisoners, route/bridge status, engineering work, orders and elapsed campaign time. Recovery and replacements require time and resources.
- Reconcile authored openings with the carried roster explicitly. Different map scales must not change the actual resources represented by a unit.
- Side commands keep their own geographically plausible rosters. Transfer forces only when orders, routes and travel time permit it.
- Treat simultaneous fronts as one time period: allocate reserves once, prevent duplicate use, then aggregate results. No free healing or instant transfer between sector maps.
- Persist choices and consume their costs exactly once. Reloading, revisiting a junction or loading the next map must not duplicate troops, supplies or rewards.
- Permit historical and alternate endings: city and army preserved, field army preserved with the city abandoned, limited escape, or surrender. Do not force every viable branch back into the siege.

Acceptance must include two runs sharing the same most recent victory/defeat result but different earlier losses, stores, route control or orders: they must retain those differences and expose different next-state consequences where relevant. A save/reload must preserve both the available choices and the chosen branch.

Implementation remains pending. Native scenario links provide destinations; the conditional decision gate, persistent ledger and state-to-scenario adapter require verified implementation and testing.

1. Chickasaw: strong Confederate defense forces withdrawal; a Union foothold produces a closer, harder Dec 29 opening. Loss of the decisive bluff position permits an early alternate ending rather than forcing the historical campaign regardless.
2. Northern approach chapters: depot/route outcomes modify delay and available stocks. They do not mechanically guarantee the result of a geographically separate battle.
3. Port Gibson: successful delay gives the Confederates more concentration time. A costly retreat removes men/guns and delays arrivals at later battles.
4. Raymond/Jackson: delay and evacuation affect the concentration timetable. Forces remain attached to their real command unless a stated branch changes orders.
5. Champion Hill: a major Confederate victory can preserve an open field campaign or lead to a junction/withdrawal branch. It need not lead to siege. A historical-style defeat leads toward Big Black.
6. Big Black: preserving bridges long enough to evacuate improves the next defense; a collapse loses guns, formations and cohesion.
7. May assaults: lost works create a counterattack or inner-line opening. Holding them with severe losses still weakens later siege resistance.
8. Relief/breakout: Johnston attacking through to the garrison and a Pemberton breakout are alternate-history scenarios, not historical battles to mislabel. Outcomes can be city held, army saved/city lost, limited escape, or surrender.

Track stable formation IDs, effective strength, surviving guns, ammunition/stores, fatigue/cohesion, leaders, prisoners, arrival delays, held works and engineering damage. Recovery is bounded by time/resources. Use different command rosters for side chapters; preserve campaign-wide effects without teleporting units. Native scenario links select authored follow-ups; bespoke conditional routing and persistent state need verified Harmony glue. Do not assume native links alone provide arbitrary victory grades, all carry-over or simultaneous-front bookkeeping.

A full historical route would be about 20–25 playable phases once the multi-day chapters are split; optional chapters and alternate paths add replay variety rather than becoming mandatory on every run. Final count follows research and tested battle pacing.

## First detailed map recommendation

Chickasaw Bayou, 150 yards/hex, with a registered master covering approximately 5×4 miles and smaller crops for the approach and main-assault phases. Anchor the Yazoo landing frontage, bayous/limited crossings, Walnut Hills, documented roads/plantations and the fortified approach. Model swamp, fordable channels and true water barriers separately. Establish the opening OOB and period-map registration before choosing final native dimensions.

## Sources

- [NPS Chickasaw Bayou battle summary](https://www.nps.gov/civilwar/search-battles-detail.htm?battleCode=MS003)
- [American Battlefield Trust: first major engagement, Chickasaw Bayou](https://www.battlefields.org/learn/civil-war/battles/chickasaw-bayou)
- [NPS campaign chronology](https://home.nps.gov/vick/learn/historyculture/campaign-for-vicksburg.htm)
- [NPS Arkansas Post](https://www.nps.gov/civilwar/search-battles-detail.htm?battleCode=ar006)
- [Mississippi Department of Archives and History: Fort Pemberton](https://www.apps.mdah.ms.gov/Public/prop.aspx?id=19094&view=facts&y=1024)
- [NPS Vicksburg siege and relief chronology](https://home.nps.gov/vick/learn/historyculture/siege.htm)
- [Library of Congress: Chickasaw Bayou period maps](https://www.loc.gov/item/99447411/)
- [Official Records: Coffeeville report](https://ehistory.osu.edu/books/official-records/024/0503)

Dates and battle sequence are historical inputs. Map extents, scales, phase splits, branch criteria and numerical tuning above are design proposals.
