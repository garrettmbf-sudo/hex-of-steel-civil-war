# Atlanta 0.4 • Rail operations

Native Hex of Steel remains in charge of finding paths, issuing orders, combat, recovery, capture, and supply. This build adds an optional goal preference for a bounded list of named infantry divisions. It applies to whichever side the computer commands on the two exact Operations Preview maps. It does not schedule historical battles or force a march on a historical date.

- **Federal western wing:** McPherson's selected divisions can use the Snake Creek approach, then shift to Resaca when the gap is secured or no longer lies ahead. Nearby western divisions can press on to Cartersville. The main army keeps its stock behavior.
- **Federal rail thrusts:** Once Marietta is friendly and the divisions are close enough, the southern wing can press East Point and Jonesborough while a different wing works toward Decatur and Stone Mountain. Capturing one line does not turn off the other assignment. Two named divisions can respond to a visible threat near their own northern depots instead of pressing the advance.
- **Confederate reserves:** A few nearby divisions can respond to visible threats to their own northern, southern or eastern rail towns. Other reserves do not automatically follow. A lost or unobserved target does not trigger a scripted counterattack.
- **Limits:** No remote objective overrides, change of player orders, forced attacks, extra movement, sabotage action, omniscient scouting, or reserve spawns. The goal filter receives only current-turn stock legal destinations and only inspects an enemy when the native game marks its hex visible. It favors a safe step toward the objective and roads when otherwise similar. Empty, unsafe, or non-progressing lists leave the original goal intact. Recovery, stationary/native-null goals, stock special orders, direct swaps, immediate visible captures, and nearby combat are kept. Low supply, ammunition or strength also returns the choice to stock.
- Assignments use the existing unit IDs and currently held objectives. The add-on stores no separate AI state.

## Install

Extract The-Gates-of-Georgia into Hex of Steel's Mods directory and enable it with HarmonyCore. Remove the old Atlanta copy rather than keeping duplicate folders. Select **GOG - Atlanta 1864 - Operations Preview - Union** or **Confederate**. Enable Complex Supplies and leave infinite ammo/fuel off for the depot rules. Start a new 0.4 game: the AI overlay is not applied to 0.2 or 0.3 maps. Without HarmonyCore, stock AI handles both sides and the optional rules are dormant. The 0.3 depot and 0.2 reinforcement mechanics are retained.

## What was actually verified

The pinned SDK defines the AI.GetTurnMovementGoal hook, the native legal-move list, and three preservation fields. The native Move caller reads the returned goal and still calls its own pathfinder. Both new native scenarios build and retain the 8,040-cell board, 14 depots, 37 opening counters and six scheduled reinforcement counters.

**340 offline checks** cover actual May 7 assembly positions, west-to-Resaca progression, separately held rail objectives, a threat moving between the eastern and southern lines, redirection of the appropriate reserves, fog-gated observation, and native fallback. This is compiler and rules-model evidence, not Steam execution, proof of tactical balance, or measured AI wins.

## Rebuild

Use the native SDK and preparation steps in [the source README](../native/README.md). Copy arrivals.txt, depots.txt and ai-waypoints.txt from BUILD_DIRECTORY/source to the Runtime directory before building the authored assembly. The game and loader DLLs are not distributed.

```sh
dotnet run --project atlanta/arrivals/Check/Check.csproj -- BUILD_DIRECTORY/source/arrivals.txt BUILD_DIRECTORY/source/depots.txt BUILD_DIRECTORY/source/native-maps.json BUILD_DIRECTORY/source/ai-waypoints.txt
dotnet build atlanta/arrivals/Runtime/Gates.Arrivals.csproj -p:HosSdkReferences=/absolute/path/to/official/Libraries
```

