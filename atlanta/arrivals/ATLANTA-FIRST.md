# Atlanta First · AI patch for the 0.6.2 campaign

**Atlanta is the Union objective. Dalton, Resaca, Cartersville and Marietta are not required captures.** This replaces the earlier opening preference that waited for the Union to own Resaca before moving on. The native deadline, victory rules and campaign report are unchanged.

- **Keep the advance moving.** Ready, supplied formations in the central group aim for Atlanta. The western wing can use Snake Creek Gap first. When there is observed resistance around Kennesaw and the group is in range with supplies, Dallas can become the alternate approach. Near Atlanta, the two wings can apply separate pressure toward Decatur or East Point. Once an approach is secured, it is not a new compulsory sequence of towns.
- **Take a rail town for a reason.** When a nearby force's supply is tightening, it can prioritize a visible depot if taking it would extend the active Chattanooga rail connection along the registered tracks. A cut in the rear, destroyed bridge or unrelated detached town does not count. The forward screen, central formations and separate rear guards need not all converge on the same point. A weak or short-supplied unit can still recover or follow stock behavior; the patch does not refill stocks, retake bridges or force a withdrawal.
- **Keep the player's options real.** Spotted resistance can change the Union's approach, but no new information comes from hidden enemy formations. The stock engine still decides legal movement, combat, recovery, railway repair and resupply. The patch only suggests already-reachable steps, keeps immediate captures and local contacts under the stock AI, and falls back to the native move if it has no safe step. It is not a complete army-level planner. It does not stretch the Confederate line automatically or award the Union supplies for an imagined capture.

## Install

First install [Atlanta 0.6.2](../dist/Atlanta%201864%20-%20Eyes%20and%20Guns%200.6.2.zip). With Hex of Steel closed, unpack the patch into the same Mods folder and replace `The-Gates-of-Georgia/Libraries/Gates.Arrivals.dll`. Keep HarmonyCore enabled and Complex Supplies on for rail-priority decisions. The patch supplies nothing else: no new save, scenario, map, unit profile or map ZIP. It introduces no new save data. Back up a campaign in progress before replacing the DLL. Keep the original 0.6.2 DLL if you want to revert.

## Verification

The authored assembly compiled against the pinned Hex of Steel official SDK. The focused suite passed **29 checks**, including continuing past unheld Resaca, choosing Dalton for a connected supply opportunity, prioritizing a flank under observed pressure, abandoning that wider approach under low supply, changing targets as ownership changes, and the real published track graph with a rear cut or destroyed bridge. The existing verification project compiles with the new policy, but only the focused suite was rerun on this update. No live AI campaign, AI win rate or balance result is claimed.

```sh
dotnet run --project atlanta/arrivals/PlanCheck -- atlanta/arrivals/Runtime
dotnet build atlanta/arrivals/Runtime/Gates.Arrivals.csproj -p:HosSdkReferences=/path/to/pinned/sdk/Libraries
```
