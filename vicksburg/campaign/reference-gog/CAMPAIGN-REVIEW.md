# Atlanta archive: campaign architecture and Vicksburg adaptation

Review date: 2026-12-11. Scope: supplied archive, metadata/IL and text configuration only. No mod initialization, Unity launch, save deserialization, game edits, or installation was performed. The small inspector uses .NET `ReflectionOnlyLoadFrom`, reads metadata/method bytes/resources, and never invokes target assembly methods. Three Arrivals methods containing `Queue<T>` could not be decoded by the Framework reflection loader; they are explicitly marked `UNREADABLE` in the dump. Conclusions below do not depend on those methods.

## Provenance: shipped DLL differs materially from current source

Archive SHA-256: `361c13ba10b3306becb48754dbee373382f07bc17a7228b73d8511849e83e4f4`. Manifest says **0.6.24**; INSTALL.md describes **0.6.6**. Neither establishes the linked-campaign implementation version.

| Archive DLL | Bytes | SHA-256 |
|---|---:|---|
| Gates.Grade | 31,232 | `041ba5d86a6353e7f1223385fa077881d0259401ec6143e1acc0405207dd648f` |
| Gates.Arrivals | 178,688 | `f1cd8fa3e5507c9749c47e850ad685adbc4e1a85c11e7eabcc043faaaeb5667e` |
| Gates.Field | 67,584 | `203629763cca952f237d4977631bd7b4a0a1f9de30e43b4bb8917322b05dce6d` |

Current `hex-of-steel-civil-war/atlanta-campaign/grade/*.cs` was compiled into an isolated evidence directory with the local Framework compiler and installed game/Harmony reference DLLs. That produces a **46,080-byte** Grade DLL, not the supplied 31,232-byte DLL. Comparing resolved IL, local-variable types and exception regions finds **53 identical common methods, 13 changed common methods, one archive-only method and 37 source-only methods**. See `campaign-metadata-summary.json` and `compare_campaign_metadata.py`.

**Do not attribute newer source features to the archive:** shipped Grade has no `EndRules`, `EndLogic`, `CarryPlan`, `PackedState`, off-map parked-unit ledger, HeroIcons, or UprightCounters classes. The archive has no `GOG-score.txt`. Shipped `HiddenOrders.Stamp` only writes the cell receipt; the newer source additionally conceals variant suffixes. Shipped after-action text displays a positive out-of-supply percentage, unlike newer source's suppressed display. Major route grading still uses retained HP only.

## Human orders, hidden enemy orders, and native links

- Human order selection uses authored scenario destinations. The stock victory/defeat screen's `NextMap`/`NextMap2` and `NextMapDefeat`/`NextMap2Defeat` offer the next pair. Grade does **not** choose a human order or replace the campaign with an independent navigation interface.
- `GOG-hidden.txt` has **329 rows**: 165 Confederate-seat bases and 164 Union-seat bases. Its **814 references** resolve to archive Maps/Cells entries: 329 base saves plus 485 alternatives. No hidden target is missing from the archive inventory.
- A base save represents the human's chosen order. Its weighted alternatives vary the opponent's order. For example, Confederate Rocky Face order 01a has base weight 0.595 and `~c1u1` weight 0.405; 01b has the same probabilities but alternative `~c2u1`. The suffix identifies Confederate/Union order indices, not a player-facing extra menu. The first/base cell does not need a suffix.
- Shipped HiddenOrders intercepts actual menu Start and the `GameData.Load(string)` call inside a local custom campaign transition. It draws with `System.Random`, loads an alternative from `Cells` if available, and records the selected variant under `gog.cell`. Missing alternatives fall back to the matching base; load failure attempts that base without recursively drawing again. Duplicate/malformed weighted rows are rejected.
- Shipped Grade intercepts `UIManager.EndTheGame`. A victory retaining **at least 75%** of starting army HP is decisive; a defeat retaining **at most 50%** is decisive. Thresholds come from `grade-rules.txt`. It then looks up `(gog.cell or FileName, win/loss)` in `GOG-grades.txt` and replaces the relevant native destination pair only after verifying both named Maps files exist. Empty destinations are allowed endings. Otherwise the authored native pair stands. Forfeit is explicitly excluded from grading.
- `GOG-grades.txt` has **857 rows** (450 win, 407 loss), and every nonempty destination is present in Maps. This is a native minor-route graph plus conditional major-route overrides. It is not evidence of five runtime result enums or a universal five-way scoring engine. Native graph and terminal reachability are being audited separately.

Evidence: `grade-il.txt`, especially `GatesGradeMod.Before` (line 713), `Started` (line 379), `Retained` (line 510), `HiddenOrders.Choose`, `BeforeLoad`, `RecoverLoad`, `Stamp` (line 3724) and `BeforeMenuStart` (line 3737). The local Build-Chain.ps1 describes the same native-link/base-cell arrangement, but the archive config and DLL supply the shipped evidence.

## What actually persists in the linked campaign

Shipped ArmyCarry wraps native core-unit import. It matches stable `[key]` suffixes on `GOG ... [key]` names, not map-local IDs. For a local, custom, single-human campaign transition it snapshots the human's core units, lets native `LoadPrevCampaignPlayers` import them, and reconciles the import with the destination's authored core units.

| State | Shipped behavior / limitation |
|---|---|
| HP, current ammunition, autonomy, morale, XP, level, Hero | Explicitly captured and restored. Commander units are included if core/keyed; Hero is an object reference during the transition. These fields are also protected from turn-one stat refresh, with HP/ammo/autonomy clamped to destination maxima. |
| Lost/captured core formations | Seen keyed destination copies are removed when absent from the human's live departure roster. Duplicate imported/authored twins are reconciled. Arrival actions for a previously seen key are suppressed. |
| Live core unit with no authored destination slot | **Retained as an imported reserve**, with ID-collision repair. The archive does not park it outside the reserve pool. Later source's parked ledger is an adaptation candidate, not a shipped feature. |
| Artillery / guns | A keyed core artillery unit carries its HP/ammo/etc. There is no separate gun-count, gun-type, captured-ordnance inventory, or battery equipment ledger in ArmyCarry. |
| Fatigue / cohesion strain | Field saves `gog.field.strain` by **integer unit ID** (0–100), and facing calibration separately. ArmyCarry neither snapshots nor remaps strain to stable campaign keys when it uses destination instances/IDs. Same-battle save persistence is implemented; reliable linked-battle fatigue persistence is **not established**, and this identity mismatch is a concrete risk. |
| Army food, ordnance, money, replacement pools, depot reserves, rail damage, engineer works | Not explicitly carried by ArmyCarry. Native behavior requires separate confirmation; Arrivals' richer ledgers do not activate on the numbered linked saves. Do not promise these as continuing campaign resources. |
| Enemy army losses/state | ArmyCarry tracks the single human player's core roster. There is no corresponding opposing-army carry ledger in this implementation. |

The retained-strength snapshot `gog.grade.start` is taken only on fresh battle setup, includes qualifying keyed combat units in reserve, excludes HQ/logistics/boats/buildings, and is capped per unit when measured: healing one unit cannot compensate for another's destruction. A duplicate key aborts or invalidates measurement. Incoming later reinforcements are absent from that initial denominator.

## Save/reload and exactly-once boundaries

- `gog.cell`, `gog.grade.start`, `gog.seen`, and `gog.carry.protected` are written to the game's ModPropertyBag. A resumed battle is not re-snapshotted; normal saved-game loading is outside the transition-only hidden-order draw. This supports keeping the same drawn opponent and casualty history across a normal reload, but was **not live tested** here.
- A new `LoadNextScenario` call is different: `HiddenOrders.Choose` always takes another `Rng.NextDouble()` for a configured base path. It does not consult `gog.cell` or any source/destination transition receipt before drawing. An ordinary failed alternative load falls back to the base without drawing again, but repeated transition calls/restarting a scenario can draw again. Native UI guards against repeated clicks were not examined; the mod alone provides no exactly-once random-choice guarantee across those calls. The RNG seed itself is not persisted.
- Departure's pending in-memory receipt is consumed before reconciliation, even if rejected; a failed load leaving the same map clears it. Arrival checks target name/country, a new map object, fresh turn one and `!MainMenu.isLoadedGame`. Repeated arrival actions are removed by stable seen key. Those are useful duplicate-prevention guards, not a transactional proof across crashes or a failed partial persistence write.
- Shipped Grade writes carry ledgers before removing duplicate/lost units. TrySet failure logs and exits; no rollback journal or cross-launch transaction receipt exists. Strong exactly-once guarantees, crash recovery, load from the end screen, and repeated transition clicks remain unverified.

## Arrivals features are scoped to a different product surface

`EntryRules.IsLocalScenario` requires **120×67** and exact named `GOG - Atlanta 1864 - ... Preview - Union/Confederate` scenarios, with multiplayer/editor exclusions. Rail rules accept only exact Rail Campaign Preview, Operations Preview or Campaign Return Preview names. Return additionally requires the exact Campaign Return Preview names. **There are no Preview .sav files in this archive inventory. Numbered `GOG 01...`/cell saves fail these name guards.**

Thus embedded reinforcement routes (six dated named arrivals), rail/depot stocks, finite replacements, fieldworks and Campaign Return logic in this DLL are not evidence that those mechanics operate in the numbered linked campaign. Campaign Return's narrative `Grade` reports Atlanta ownership, rail connection and army condition; `Display` temporarily appends captions then restores them. It does not set NextMap links or decide the linked campaign grade. The arrival receipt logic reconciles successful roster insertion with native event ExecutionsLeft/Processed fields and leaves failed insertion pending, but it is also behind the preview activation guard.

Evidence: `arrivals-il.txt` `EntryRules.IsLocalScenario` (line 12338), `IsRailScenario` (12367), `IsReturnScenario` (12397), `GatesReturnMod.Active` (7897), `Display` (8509), `GatesArrivalMod.BeforeSpawn` (764) and `RestoreSpawn` (905); embedded resource text in `arrivals-resources.txt`. Field is a separate DLL and has broader activation, so this finding does not disable Field generally.

## Adaptation recommendation for Confederate Vicksburg

Reuse the **architecture**: native two-order choices, explicit base/hidden opposing-order cells, validated destination pairs, stable brigade keys, and preserving the destination's deployment while restoring brigade losses. Keep Confederate-seat authoring only, with Union plans hidden and weighted by the current strategic situation. Reuse isolated pure rules/tests from newer local source only after treating them as a new implementation.

**Hex of Steel is the rules authority.** The local Atlanta source describes weights and major/minor labels derived from an earlier campaign's payoff table. That is provenance, not a Vicksburg requirement. Author and calibrate choices, probabilities, combat abstractions and outcome gates for Hex of Steel and the Civil War setting; preserve none of that earlier rules/calibration by default.

For campaign-long consequences, add an explicit versioned Confederate campaign ledger: brigade strength, gun inventory, commanders, ammunition/food, fatigue by stable brigade key, replacement access, transport/river access, and named strategic commitments. Record an order's durable consequence once with transition/source/destination receipt IDs. Merge routes only while retaining that state; a graph that converges to a shared map alone cannot remember an early decision. Prevent unused formations from appearing as freely deployable reserves unless the campaign intends that option.

Make siege a conditional branch: preserved crossings, an intact field army, communications and a successful relief/withdrawal path must permit other endings. Author distinct major/minor win/loss destinations from Confederate objectives; avoid reusing Atlanta's universal retained-HP thresholds as the only strategic measure. Model Union pressure and losses sufficiently to avoid a pristine enemy army at every battle.

Before promising operation, verify a short chain with: wounded brigade/artillery/leader carry; a formation absent for one battle returning later; destroyed-unit reinforcement suppression; repeated saves/reloads without reroll or duplicate receipts; failed destination fallback; fatigue continuity despite different destination unit IDs; persistent food/ammo/river choices; both an attainable siege path and an attainable non-siege ending. No such runtime verification is claimed by this read-only review.

