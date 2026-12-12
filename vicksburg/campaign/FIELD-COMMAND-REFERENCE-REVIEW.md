# Field Command reference review for Vicksburg

Reviewed source: [atlanta-is-ours, pinned revision 08f380555d6daffabcd2a7cbb462f93f192f1b15](https://github.com/garrettmbf-sudo/atlanta-is-ours/tree/08f380555d6daffabcd2a7cbb462f93f192f1b15/hos-tactical-campaign/field-command).

Status: source review and offline arithmetic/parser probe. No Field Command DLL installed, no changes made to Atlanta, no new Vicksburg battle released. Further map selection is paused at the user's request. This supplements the earlier Gates of Georgia archive audit; source at this revision is not evidence that the archive's shipped DLL implements or enables every behavior.

## What to reuse

| Source | Behavior and Vicksburg use |
| --- | --- |
| Rules/ plus Runtime/Board.cs | Separate testable calculations from the adapter that reads Hex of Steel state. Keep native movement legality, combat pipeline, supply tracing and victory/campaign transitions as the foundation. |
| Runtime/ConductMod.cs; Rules/Conduct.cs | Postprocess AI.SortUnitsForBestStrategicPlayOrder: contact first, then engineers, HQ, formed infantry, other infantry, guns and cavalry. The implementation breaks final ties by original list index, not Unit.ID despite the introductory comment. Useful formation execution layer for Union AI; not a planner by itself. |
| AI.GetAttackRiskRewardRatio postfix | Adjust the native attack desirability for frontal works, flank and rear; preserve negative native refusals. Useful for Union reconnaissance, preparation and alternate approaches. Still needs an adaptive commander to assign sectors, reserves and phase changes. |
| Runtime/CombatMod.cs | Directional entrenchment and constructed terrain cover, flank/enfilade effects and repeated frontal assault penalties. Modify specific native damage steps and their existing breakdown totals. Reuse concepts with small-scale calibration and coordinated patch ordering. |
| Runtime/CommandMod.cs | Formation-specific superior and army fallback; reward keeping brigades near the right HQ. Replace the operational role schema with a brigade/division/corps hierarchy suitable for the selected battle. |
| Runtime/CohesionMod.cs | Separate bounded strain from native Morale. Avoid changing native surrender/retreat thresholds merely to simulate fatigue. Recalibrate per tactical turn and store by permanent formation identity for campaign use. |
| Runtime/HaulMod.cs | Reweight native supply-route tile penalties for rail, roads, ground, bridges and weather, using native route presentation. Initially leave disabled until Vicksburg supply and turn cadence are specified and tested. |
| Runtime/ModStore.cs; Rules/Packed.cs | Save-backed bounded state using GameData._modDataBag, with explicit session-only fallback. Good starting pattern, but campaign state must not silently fall back to a temporary session store. |
| Runtime/SeamAudit.cs | Check expected native hook signatures and report disabled groups visibly. Extend with map scope, roster match counts, version/profile identifier and patch-conflict diagnostics. A hook being armed is not proof of correct behavior or roster coverage. |
| Runtime/FacingWatch.cs; Rules/HexGrid.cs | Measure native rotation against actual adjacent movement rather than guessing. Validate all six directions and rotated map orientation before using facing to alter combat. |

## Confirmed probe results

A small standalone C# program compiled the pinned Rules/ sources and used StreamReader on the fetched settings files. It did not load Unity or execute runtime patches.

- Operational field-rules.txt parsed: command reach 4, cavalry total reach 10.
- Unchanged field-rules-tactical-proposal.txt failed: **field-rules line 7: expected key = value**. The file contains U+FEFF before its second header after the added preamble. StreamReader removes an initial byte-order marker, not an embedded one; stripping the comment leaves that embedded character as a malformed line.
- After removing U+FEFF characters in the probe only, the proposal parsed. Reach 14 plus CavalryBonusReach 28 produces **42 total hexes**, not 28. Command.Multiplier adds the bonus; the parser bounds the two fields independently to 40, not their sum. If 28 total was intended at 125 yards, the bonus would be 14. That is a semantics correction, not a Vicksburg balance recommendation.
- Five consecutive turns with full movement, attacking and receiving an attack, supplied and in good weather, reached strain 100 (spent) using the proposed 10 + 12 + 7 gains per turn. This deliberately intense arithmetic case proves accumulation speed, not that an ordinary brigade will behave this way in-game.

Local reproduction: field-command-reference/run_probe.py and Probe.cs, with the pinned fetched sources under source/. No runtime compatibility or live balance claim follows from this probe.

## Adaptation requirements before implementation

1. **Scope explicitly.** Board.Active checks single player/editor state, but has no Vicksburg map identity check. Formation recognition requires the hardcoded GOG name prefix, terminal bracket key and exact country match. Introduce a Vicksburg namespace/map manifest and unique permanent keys; report every unmatched authored unit. Do not reuse Atlanta surname keys or attach this globally.
2. **Represent brigade command honestly.** FieldRole only has Army, Corps, Division, Cavalry, Artillery and Engineer. IsCommand recognizes only Army/Corps. A tactical division HQ cannot simply be assigned Division and expected to behave as a commander. Update roles, roster validation and HQ lookup together.
3. **Carry identity across battles.** Strain is indexed by native numeric Unit.ID. Transition code can reassign those IDs. Save/load of one map is different from campaign transfer: reconcile by permanent formation key, record losses/reserves, and test transfer after ID changes. Carry Confederate and Union campaign consequences explicitly.
4. **Keep a separate campaign ledger.** This folder stores strain and facing calibration. It does not itself implement branching battle selection, strength/gun/stores persistence, time costs or an optional siege. Use native next-scenario choices plus a tested transition adapter where extra conditions are needed.
5. **Build the Union command layer above these hooks.** Assign objectives and routes, coordinate brigades and guns, retain reserves, react to confirmed Confederate threats, and change approach after failed assaults. Give orders using information the Union can legitimately know. March ordering and attack multipliers alone do not guarantee concentration, flanking or deadline success.
6. **Audit overlapping patches.** Vicksburg already has rules/fire/command/siege patches. Give each native hook one coordinated policy, with deliberate ordering where multiple patches remain. Do not stack two copies of entrenchment, assault, fatigue or supply penalties.
7. **Calibrate distance and time separately.** At 150 yards, one mile is about 12 hexes and two miles about 23–24; these are geometric references, not selected command radii. Neither the old operational defaults nor the 125-yard experiment is a balanced Vicksburg profile. Measure actual movement, attacks, fatigue and recovery under the eventual turn length.
8. **Verify native visibility semantics.** ConductMod.InContact checks Tile.isVisible. Confirm this reflects the AI owner's knowledge in the current game before relying on it; do not assume a shared tile flag is an owner-specific intelligence API.
9. **Verify facing and works persistence.** FacingWatch watches rotations whenever Board.Active succeeds, without a formation check. Map/formation scope and saved calibration version need tightening. Unit facing is also distinct from a fixed earthwork's historical orientation; choose and test which controls each prepared position.
10. **Show useful explanations.** Existing damage breakdown slots expose the total modification, but labels remain stock categories. Add concise player-readable explanations of command/strain/works where needed and compare preview with actual combat.
11. **Fix data validation deliberately.** FieldRules accepts arbitrary unused key names and does not explicitly reject NaN/infinite values before its range comparisons; strict parser comments overstate some guarantees. Validate known keys and finite numbers in any adopted adapter.
12. **Treat map work separately.** This is a combat/AI adapter, not a map authoring system. It does not fix objective names, creek movement costs, road/rail connectivity, geographic accuracy, readability or counter mirroring. Those still require native map/asset authoring and route tests.

## Promotion evidence required

Compile against the installed game and HarmonyCore; check signatures and patch conflicts. Compare identical saves with one rule group enabled at a time. Exercise front/flank/rear attacks, HQ removal, fatigue/rest, crossings and native supply. Observe Union movement and assault choices for a complete phase. Reload and transition to a second authored battle with reassigned IDs; confirm both armies' permanent identities and losses survive and unavailable branch options remain unavailable. Retain the exact build/profile and saves. Until then, describe this as reusable source and experiments, not tested Vicksburg gameplay.
