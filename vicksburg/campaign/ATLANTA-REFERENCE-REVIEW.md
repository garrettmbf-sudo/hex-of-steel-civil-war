# What to reuse from The Gates of Georgia for Vicksburg

Review of the user-supplied archive, 11 December 2026. Design/adaptation record, not an installed Vicksburg implementation.

## Governing requirement

**Hex of Steel is the target and rules foundation.** Historical terrain, formations and source maps inform the Civil War setting. Another game's stacking, combat, turn scales, victory grades, payoff tables and AI probabilities are not requirements. Reuse working HoS integration patterns, then author and tune Vicksburg for the actual HoS engine.

Vicksburg remains Confederate human versus Union AI, principally brigade maneuver counters at 150 yards/hex, with tighter assault sectors where useful. Earlier battle events and choices must persist across all later branches. Siege is one possible route.

## Exact reference package

- Archive SHA-256: `361c13ba10b3306becb48754dbee373382f07bc17a7228b73d8511849e83e4f4`.
- Manifest: 0.6.24. Some included install/art notes describe older preview builds.
- 814 native scenario files: 329 visible `Maps` entries and 485 alternate `Cells` entries. These are not 814 distinct historical battles.
- Four custom libraries: `Gates.Grade`, `Gates.Arrivals`, `Gates.Field`, `Gates.Counters`.
- All ZIP entry CRCs passed. No archive libraries were initialized, no saved .NET objects were executed, and no game/mod/save/settings were changed.

The full inert audit parsed all 814 scenarios with zero parse failures or duplicate scenario names. All 3,008 nonempty native next-scenario slots resolve to supplied scenarios. All overlay references resolve to 21 supplied overlay images. A combined potential graph of native links, grade overrides and hidden variants reaches all 814 files from the five opening order entries and has 24 terminal nodes. This is a reference/coverage check, not proof that every route is attainable under live result conditions or loads successfully in the client.

The shipped Grade library is 31,232 bytes; rebuilding nearby current source yields a materially different 46,080-byte implementation. Therefore source features and archive behavior must be tracked separately.

## Reusable campaign architecture

The archive implements a concrete form of the native campaign flow the user described:

```mermaid
flowchart TD
  A[Play a native HoS battle] --> B[Native victory or defeat]
  B --> C[Grade layer may replace the relevant destination pair]
  C --> D[Player chooses a configured native follow-on option]
  D --> E[Hidden opponent order selects the actual scenario cell]
  E --> F[Native load and core import, reconciled with authored deployment]
  F --> A
```

Each visible base scenario encodes the human's order. Weighted hidden variants encode the opposing order; the new battle can therefore use a different deployment, timing and authored situation without showing every opposing plan as a player menu choice. `GOG-hidden.txt` has 329 valid rows, each with two or three weighted candidates including its base; every referenced file exists and each probability sum is valid within rounding tolerance.

`GOG-grades.txt` has 857 override rows. The shipped grade policy uses retained human army HP to choose decisive outcomes and replace the relevant native destination pair. Its thresholds are tuning, not mandatory Vicksburg rules. Reuse the destination validation and native buttons, while grading Vicksburg by the battle's actual objectives: time bought, troops/guns saved, crossings, routes and supplies.

**For Vicksburg:** native links and hidden cells should be driven by a versioned campaign ledger. A shared later map must still receive the consequences of earlier choices. Persist the selected opponent order once per transition; the archived random draw is not protected against every repeated transition invocation.

## Reusable carry-over pattern, with required extensions

Shipped ArmyCarry reconciles the human core roster by bracketed stable formation keys rather than treating a map-local unit ID as permanent identity. It restores HP, ammunition, autonomy, morale, experience, level and Hero data onto the next authored formation. It suppresses previously lost copies/arrivals and avoids duplicate imported/authored twins. This is valuable groundwork for preserving the next map's deployment while retaining losses.

Its limits are material:

- It explicitly handles the human core army, not an equally persistent opposing army.
- An imported survivor without an authored slot can remain available as a native reserve. Vicksburg needs to decide whether that unit is geographically available before allowing deployment.
- It has no separate carried gun inventory, captured ordnance, army food, depot/replacement pool or persistent route/works ledger.
- Field fatigue is stored by integer unit ID, whereas ArmyCarry reconciles stable keys and can change instances/IDs. Linked-battle fatigue continuity is not established.
- Normal saved-battle loading avoids the hidden-order draw, but repeated configured next-scenario calls can draw again. Exactly-once decisions/rewards/costs need a transition receipt and tested recovery behavior.

Use permanent Vicksburg brigade/battery/commander identities, explicit role validation and a ledger keyed by those identities. Carry finite strength and resources with legitimate recovery, replacements and travel time. Record both armies sufficiently to prevent a fully replenished Union opponent at every new battle.

## Useful tactical rules and AI ideas

Shipped Field contains directional constructed-cover treatment, flank/enfilade adjustments, repeated frontal-assault penalties, strain, assigned-command effects, terrain/weather supply weighting, AI activation ordering and attack-desirability bias against frontal works. These hooks feed the native combat breakdown and are data-tunable. Those are reusable techniques; they are not evidence of balanced or observed play.

Adapt selected policies into the Vicksburg rules/controller rather than layering duplicate modifiers. Existing Vicksburg code already touches command, marching/morale, supply, per-turn recovery, counter rotation and Union attack/order hooks. Define one owner for each policy and one coherent breakdown.

The source field calibration assumes an operational division-scale product, including four-hex command distance and one-day turn strain. At 150 yards/hex those assumptions change completely. Rebuild the brigade→division→corps hierarchy, movement/fire ranges, command reach, supply and recovery against native HoS behavior and integer damage resolution.

## Activation and identity findings that prevent blind copying

- Arrivals' depot, replacement, engineering and Campaign Return features require exact older 120×67 Preview scenarios. No such Preview scenario files occur in the archive's numbered campaign inventory. Their presence in a DLL does not make them active on the linked battles.
- Counters also targets only two exact older Campaign Return Preview scenarios. Vicksburg already has an upright-counter/camera presentation layer; use its appropriate transform and validate logical facing separately.
- Field is broader, but uses an older 45-entry operational OOB. Only three of 94 units in the first inspected tactical map match it, through ambiguous keys. For example, a brigade named `[polk]` can be classified as the old corps commander; `[mccook]` can acquire the old cavalry role. This is a verified eligibility/data mismatch, not a live observed combat result.
- The “6 of 6 rules armed” message counts adapter groups, not correct formation coverage. A successful hook registration is not proof that the correct units receive the correct behavior.

A Vicksburg acceptance gate must report the exact supported maps and roster coverage, reject ambiguous identities/roles, and validate against the current installed game references.

The full native inventory contains zero matches for the old 120×67 Preview guards, confirming that the shipped Arrivals/Counter preview scopes do not cover the numbered campaign in this archive.

## Maps, art and authoring tools

The package contains reusable visual techniques: a coherent terrain surface, differentiated woods/ridges, connected creek/road/rail strokes, detailed settlement footprints, named landmarks and separate formation art. The Ezra Church and Rocky Face overlays were visually inspected from the archive; they are source/overlay artwork, not screenshots of the running game. Their dimensions are 6325×8192 and 8192×6326 respectively.

Use the native overlay registration/painter pattern to create new, smaller Vicksburg battle maps from appropriate historical sources. Reuse rendering methods and visual hierarchy, not Georgia geography or unverified creek/bridge behavior. Keep native terrain, flags/objective names and overlay art synchronized, following the Civil War mapping guide. Each scenario variant must have works, crossings and objective presentation matching its actual opening state.

## Next Vicksburg implementation slice

1. Build one registered Chickasaw Bayou terrain/roster specimen using HoS rules at 150 yards/hex.
2. Create a short two-battle chain with two meaningful Confederate follow-on orders and a hidden, legal Union response.
3. Persist a wounded brigade, depleted battery, commander state, supplies, fatigue and a held/lost crossing. Demonstrate that different earlier histories produce different next-state consequences even when the latest native result is the same.
4. Verify loss suppression, temporarily absent formations, reserve availability, save/reload, repeated transition clicks, failed-load fallback and no reroll/duplicate costs.
5. Expand the campaign graph only after this loop works in the native client. Author both reachable siege and non-siege outcomes.

## Evidence and remaining limits

Detailed read-only reviews are `evidence/campaign-review.md` and `evidence/field-review.md`. Package inventory, configuration-link checks, native scenario/link audit and exact module hashes are retained with this review. Full method dumps stay local as inspection evidence; no game assemblies are redistributed.

Static/metadata evidence establishes that code and references exist and explains their intended execution. It does not establish that every scenario loads, that core transitions behave correctly in Unity, that AI plays well, or that the campaign is balanced. Those remain live acceptance work for the adapted Vicksburg implementation.
