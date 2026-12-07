# Routes to Atlanta · Updated AI patch for 0.6.2

This supersedes **Atlanta First** and includes its supply and objective rules. Atlanta remains the Union's objective. The patch does not add another game map, change the order of battle, or invent new crossings.

**What changed:** the AI used to score an otherwise legal destination largely by distance on the map. A short move toward Atlanta could therefore outrank a usable detour even if the shortcut ran into a closed crossing. The new lookahead scores the onward route on Hex of Steel's actual hex links with the scenario's movement costs. An intact detour can outrank the superficially direct step, even when the first move is sideways. The estimate excludes impassable river tiles, destroyed bridges, and intervening enemies the Union can currently see. An enemy at the objective can still be approached; the stock game resolves contact there. Hidden forces do not affect the route estimate.

The lookahead changes **which already-legal move the AI prefers**, not which moves the game permits. Guard duties, immediate captures, local battles, stock recovery and supply remain in charge. A well-supplied offensive formation can return its attention to Atlanta if its preferred flank produces no safe progress. The patch does not pull a rear guard off a depot or send a short-supplied formation forward by default. If the estimate cannot find a usable route, stock planning keeps control. No new save fields are introduced, and Confederate AI orders are unchanged.

## What was verified

- **41 policy checks** passed, including a case where two moves are currently legal but the geographically direct one goes toward a destroyed bridge. The test also closes both routes, repairs the bridge, and verifies that the AI does not invent an unavailable move.
- The exact published 0.6.2 ZIP was read with the pinned official SDK. The route estimate used all **47,494 native neighbor links** and checked all **five standing bridges** for both scenario editions. Closures raised the route cost for real approaches. For example, closing the Etowah railroad crossing added 29 movement points to its worst tested neighboring approach; some Bolton approaches passed beyond the lookahead budget. These are routing estimates, not turn counts.
- This isolates the next map weakness: some closures can be very punitive with the present bridge network. No additional ferry or ford was added in this patch. No live AI campaign or client performance test is claimed.

## Install

Install the [full Atlanta 0.6.2 package](../dist/Atlanta%201864%20-%20Eyes%20and%20Guns%200.6.2.zip) first. With the game closed, extract this small patch into the same Mods directory and overwrite `The-Gates-of-Georgia/Libraries/Gates.Arrivals.dll`. Do not stack it on top of a separate copy of Atlanta First; it already includes that code. Keep HarmonyCore and Complex Supplies enabled. As with any mod update, back up an in-progress save before switching DLLs.

## Reproduce

```sh
dotnet run --project atlanta/arrivals/PlanCheck -- atlanta/arrivals/Runtime
dotnet run --project atlanta/arrivals/NativeRouteCheck -- EXAMPLE_SDK_LIBRARIES "Atlanta 1864 - Eyes and Guns 0.6.2.zip"
dotnet build atlanta/arrivals/Runtime/Gates.Arrivals.csproj -p:HosSdkReferences=/path/to/pinned/sdk/Libraries
```

NativeRouteCheck intentionally reads only the exact project-authored, hash-pinned release archive; it is not a general-purpose save reader.
