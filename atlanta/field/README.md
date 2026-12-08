# The Gates of Georgia · Field Command

**What this is:** one additional mod assembly, `Gates.Field.dll`, holding eight
rules that make the Atlanta campaign behave like the campaign it was. It sits
beside the existing Gates modules and changes none of them.

**Status:** Atlanta 0.6.20 playtest. The revised module builds against the pinned SDK and passes 909 offline checks. Claude reported preflight against the installed 8.5.2 assembly for his original handoff. **The combined version has not been played.** No balance claim is made about
any number in `Runtime/field-rules.txt`; those are a starting position, and the
file exists so they can be argued with and changed without a rebuild.

---

## 1. The problem this solves

Hex of Steel is a Second World War engine, and its combat arithmetic carries
1944 assumptions: units shoot at range, breakthroughs get exploited, terrain
cover is incidental, and a position that has been attacked once is softer the
second time. The Atlanta campaign turned on four facts the engine does not
model at all.

1. **A division in works could not be taken frontally at any acceptable
   price.** Sherman tried at New Hope Church and Pickett's Mill, tried again at
   Kennesaw, and then stopped trying. Everything else about the shape of the
   campaign follows from that.
2. **A line could be turned.** Fire into a flank or a rear, against a formation
   facing the wrong way, was decisive in a way that no weight of frontal fire
   was.
3. **An army could only operate as far from its railhead as wagons could
   haul.** That is why a hundred-mile campaign slid down the Western &
   Atlantic rather than going anywhere more interesting.
4. **An army could not fight every day.** Formations were used up by marching
   and fighting and had to be rested.

Add command reach — why corps mattered — and the historical shape of the
campaign stops needing to be scripted. It emerges because the player, and the
AI, face the choices Sherman and Johnston faced.

That is the whole design brief. Nothing here adds a courier model, an
activation engine, individual wagons, brigade casualty tracking, or a
replacement for anything the engine already does well.

## 2. The eight rules

The works rule has two halves, because the build expresses cover two different
ways — as entrenchment and as named terrain — and both have to point the same
direction or the design does not hold.

| Rule | What it does | Where it hangs |
| --- | --- | --- |
| **works** | Fieldworks point somewhere. Full value frontally, roughly half from a flank, almost nothing from the rear. Scaled by the ground they are dug in and by the attacking arm. | postfix on `Unit.ApplyEntrenchmentDamageModifier` |
| **works (ground)** | The same arc logic for the build's *named* prepared positions — Rocky Face, Dug Gap, Little Kennesaw, the Atlanta exterior line — which are authored as tiles with a large `DamageModificator`, not as entrenchment. Only the constructed share is made directional; the woods and the ridge still help all round. | postfix on `Unit.ApplyTerrainDamageModifier` |
| **flank** | A turned flank, and converging fire from more than one quarter, as the thing that actually breaks a position. Cavalry presses harder; a headquarters caught in flank suffers more. | postfix on `Unit.ApplyEncirclementDamageModifier` |
| **assault** | The second and third attack of the day on the same works go in over the ground and the losses of the first. Frontal only — an attack from a new quarter is not a repeat. | postfix on `Unit.ApplyRepeatedAttacksDamageModifier` |
| **cohesion** | Strain, 0–100, accumulated by marching, attacking, being attacked and going short of supply; shed by standing still in supply. Costs a formation part of its attack and part of its return fire. | prefix on `Unit.NextTurn`, postfix on `Unit.ApplyMoraleDamageModifier` |
| **command** | A division beyond its commander's reach is a worse instrument than the same division in hand. Falls back to the army commander at a small penalty. | postfix on `Unit.ApplyCommanderDamageModifier` |
| **haul** | Supply cost weighted by rail, road and broken country, with mud in the rain and a bottleneck at every bridge. | one postfix on `Tile.GetTileSuppliesPenalty`; the native route method consumes that result |
| **march** | The AI advances as a body: contact first, then engineers, then headquarters, then divisions already touching their own command, then the rest, then guns, then cavalry. | postfix on `AI.SortUnitsForBestStrategicPlayOrder` |
| **discipline** | The AI stops walking into earthworks, and starts preferring a flank. | postfix on `AI.GetAttackRiskRewardRatio` |

### Why it costs no interface work

`Unit.GetPotentialDamage` runs a chain of about thirty small
`Apply*DamageModifier` steps. Each adjusts `Unit.FinalDamage` and records what
it did in its own breakdown field, and the battle preview prints those fields.
Every rule here writes its change into the matching breakdown field, so
**every effect this module has appears in the game's own battle preview.**
Nothing it does is hidden from the player, and there is not one line of UI code.

The same trick carries the logistics rule: because the haul weighting
re-weights the penalty the engine's own supply trace computes, the native
supply overlay, the native route display and the native encirclement
calculation all become a logistics picture for free. A cut rail line gets long
and expensive by the engine's arithmetic, not by a rule bolted on top of it.

## 3. What was read out of the game rather than assumed

Everything below was established against the installed `Assembly-CSharp.dll`
(8.5.2, Unity 2022.3.62f3, Mono backend) by reflection and by decoding IL, not
by guessing. Each fact is load-bearing for a rule above.

- **Board geometry.** `Utils.ConvertToAxial` was sampled across the lattice and
  compared against every candidate offset formula, then confirmed against
  `Utils.GetAxialDistance` over the two-ring of both an even and an odd column.
  The engine uses `q = col`, `r = row − (col + (col & 1)) / 2` — odd-q offset
  over flat-top hexes in columns, row increasing southward. The 24 sampled
  values are in `Tests/Program.cs` as a regression check, so a future engine
  change to this would fail the checks rather than silently skew every arc.
- **The entrenchment step** is
  `reduction = round(baseDamageMinusArmour × Database.entrenchmentDamageModifier × target.EntrenchmentLevel)`,
  subtracted from both `FinalDamage` and `entrenchmentBreakdown`; it returns
  early for retaliation and for partisan, patrol-boat and flamethrower
  attackers. `entrenchmentDamageModifier` is a *static* field. The works rule
  re-weights what that step actually did rather than recomputing it, so all of
  those exclusions keep working untouched.
- **The repeated-attacks step** only fires when the attacker is a plane, a boat
  or artillery (`attacker.Type == "Plane"`, `FilterType == "FilterArtillery"`,
  `FilterType == "FilterBoat"`), and is gated on the client's
  `DamageReductionRepeatedAttacks` option. **Infantry assaults get no
  diminishing return at all in stock.** That is the hole the assault rule
  fills, and it is why the rule is not a duplicate of an existing one.
- **The AI attack figure.** `AI.CheckForAttack` calls
  `GetAttackRiskRewardRatio`, branches away on less-than-zero, and branches
  away on not-greater-than the running best. So a larger figure is a *more*
  attractive attack and the AI takes the maximum. Scaling it down discourages
  an attack without vetoing one, and the discipline rule deliberately never
  pushes a positive figure to zero — refusing an attack outright stays the
  engine's decision, so the AI can still assault when assault is all that is
  left. Getting this backwards would have made the AI *prefer* frontal
  assaults on works; it was worth reading the IL to be sure.
- **Which breakdown field each step writes**, confirmed per method, so every
  effect lands in the slot the preview attributes to the right cause.
- **Per-save mod state.** `GameData._modDataBag` is a `ModPropertyBag` —
  typed key/value, 1024 entries, 4 MiB, serialised with the save. Strain and
  the facing table live there under two keys. This is the engine's sanctioned
  channel; the module does not encode state into a dummy `Event`.

### The one thing that could not be read, and what is done about it

The engine stores facing as one of eight `FacingRotations` values and sets it
in `UnitGO.RotateUnit`. Which hex face each name means follows naturally from
the board geometry, but that is still a reading of what the names *ought* to
mean.

So rather than trust it, `FacingWatch` watches the engine do the work: in a
postfix on `RotateUnit`, both the face the unit just moved along and the
rotation the engine chose are known, which pins the mapping down exactly. One
observation settles one rotation value, the table is kept in the save, and the
measured value takes precedence from then on. Being wrong about the assumed
mapping is therefore self-correcting within the first few moves of a campaign
instead of permanently wrong — and if that hook is ever lost, the assumed
mapping still stands.

## 4. Scope, and how it fails

**Single player only.** The module stands down for play-by-email, for realtime
multiplayer and in the map editor, in line with the other Gates modules and
with the engine's own mod-signature checks on gameplay content.

**Scoped per formation, not per scenario.** A unit takes part only if the
permanent scenario key in its name — the `[bate]` in
`GOG Bate's Division [bate]` — appears in `Runtime/order-of-battle.txt` and its
country matches the side recorded there. Everything else on the board keeps the
stock rules exactly: another mod's units, a stock scenario, a later Atlanta
build that adds formations this table has not heard of. That is why there is no
list of scenario names to go stale, and why installing this cannot affect a
game it was not meant for.

**Every rule stands down on its own.** `SeamAudit` declares every method,
field and property each rule needs and checks them all before anything is
patched. A rule whose seam has moved does not load, and the stock rule applies.
A malformed line in either data table stops the whole module rather than
loading half a rule set — a typo should not quietly change the campaign.

**Failures are visible.** The existing modules fall back to stock correctly but
report only to `Player.log`, which means a game update that moves one method
can quietly delete half a design. This one writes a full audit to the log *and*
puts one line in the client when a scenario starts:

```
Field Command: 6 of 6 rules armed.
Field Command: 4 of 6 rules armed - stock rules kept for haul (seam missing), conduct (seam missing).
```

**Nothing touches `Unit.Morale` or hit points.** Morale feeds the engine's
retreat and surrender thresholds, and a mod that leans on it can produce a
death spiral that looks like a bug. Strain is kept entirely separate and
capped: the worst it can do is make a formation a poor instrument until it is
rested.

**An attack always does something.** `works_min_damage_fraction` guarantees a
share of the open-ground damage survives however much earth is in the way, so
no position can become literally untakeable, and `works_max_scale` bounds the
combined multiplier so a data error cannot do it either.

## 5. The order of battle

`Runtime/order-of-battle.txt` places all 45 counters the build ships. It
follows the standard organisation of the two armies in May 1864, with one
deliberate abstraction: on the Federal side the counters that exist are the
three army commanders rather than the corps commanders, so the divisions of the
Cumberland, the Tennessee and the Ohio report to Thomas, McPherson and
Schofield directly. That is also the level at which the three Federal armies
actually manoeuvred. Blair is present as a counter and keeps XVII Corps under
him. On the Confederate side the corps commanders do exist and are used as
such: Hardee, Hood and Polk under Johnston.

The table is validated on load — every parent must exist, be on the same side,
and itself be a command; every chain must reach an army; no cycles.

## 6. Building and checking

No .NET SDK is needed. The source is kept inside C# 5 so that the compiler
shipping with the .NET Framework can build it, and it compiles unchanged under
`dotnet build` as well.

```powershell
atlanta\field\tools\build.ps1              # build, 908 checks, pre-flight
atlanta\field\tools\build.ps1 -Install     # and copy into the live mod
```

Three things are checked, in order.

1. **909 offline checks** over everything in `Rules/`, which references nothing
   from the game. These include walking every in-bounds face-step of the
   120 × 67 board — about 47,000 of them — to confirm each is adjacent, each
   face recoverable and each opposite face returning; the engine's own axial
   values as a regression
   fixture; monotonicity and bounds for every curve; that strain can reach the
   ceiling under twenty hard days and return to zero under twenty quiet ones;
   that the march comparison is a total order; that the codecs reject
   malformed input rather than half-reading it; and that the two shipped data
   tables parse and validate through the same code the mod runs at load.
2. **The mod compiles** against the installed `Assembly-CSharp`, which is what
   catches a wrong member name or signature.
3. **Pre-flight** loads the built assembly the way the game will: one concrete
   public `GameModification` subclass with a public `(Mod)` constructor, both
   embedded tables present and parsing, and — using the module's own
   `SeamAudit` rather than a separate list that could drift — **every Harmony
   seam all six modules need confirmed present in the installed game.**

Under `dotnet`:

```sh
dotnet run --project atlanta/field/Tests -- atlanta/field/Runtime
dotnet build atlanta/field/Runtime/Gates.Field.csproj -p:HosSdkReferences=<refs>
```

## 7. Installing

`Gates.Field.dll` goes in `The-Gates-of-Georgia/Libraries/` beside
`Gates.Arrivals.dll` and `Gates.Counters.dll`. It needs **HarmonyCore**
(Steam Workshop `3574617535`) subscribed and active, which is where
`0Harmony.dll` actually lives — the game does not ship it. Do not bundle a
second copy of Harmony; HarmonyCore carries 2.4.1 and a second `0Harmony` in
the same Mono domain is asking for trouble.

Strain and the facing table are new per-save state, so start a fresh campaign
to see cohesion from the first day. An existing save will load and simply begin
with every formation fresh.

## 8. What has not been done

- **No play.** Not one turn. Every claim above is about code and data, verified
  offline; none of it is a claim about how the campaign feels.
- **No balance.** The numbers in `field-rules.txt` are a considered starting
  position, not a tested one. The first real work on this is a Dalton–Resaca
  opening played twice, once with `module_works` and `module_flank` off and
  once on, to see whether frontal assault has actually become the wrong answer
  and flanking the right one.
- **No AI fixture.** `DEVELOPMENT_PLAN.md` §6 asks for a controlled
  stock-versus-patch comparison before any AI claim is certified. The two AI
  rules here are deliberately small and bounded, but they have not been
  through that gate.
- **Artillery is not modelled as artillery.** The build gives corps artillery a
  range of 1. Counter-battery, enfilading a line with guns and the difference
  between a battery in the open and one in a redoubt are all out of scope here.
- **No live interaction testing with the other Gates modules.**
