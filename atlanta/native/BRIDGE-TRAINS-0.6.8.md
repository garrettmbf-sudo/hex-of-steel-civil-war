# Atlanta 1864 · Bridge Trains (0.6.8)

[Gameplay updater](../dist/Atlanta%201864%20-%20Bridge%20Trains%200.6.8.zip) · [Optional atlas updater](../dist/Atlanta%201864%20-%20Pontoon%20Overlay%200.6.8.zip) · [Lay’s Ferry before and after](../ground/resaca-proof/Lays%20Ferry%20-%20closed%20and%20open.jpg)

Install the gameplay updater over **0.6.7**. Close Hex of Steel first, merge the mod folder and keep HarmonyCore enabled. If you use the four-part 0.6.7 Resaca Atlas, merge the tiny atlas updater too. It replaces the loader, not the artwork plates. No new start is needed for a **0.6.7** campaign; older saves still need the 0.6.7 board for its new crossings.

### Supply decides whether a bridge can open

At the damaged or unbuilt registered crossings, a named engineer must stand on the worksite with some carried stores. On the default complex supply settings, it must also trace a **fresh 35% or better** supply route through a bank to a genuine source. The repair button and the computer’s repair routine run the same check before either spends the stock action. A broken depot crossing cannot feed its own construction, and another broken bridge cannot feed it from farther along the route.

The supply trace relaxes only the worksite’s own initial cost for the querying engineer. It does not set a bridge intact, let another unit cross, modify the depot economy, or cache an approval. The existing Hex of Steel supply-routing and bridge state are the source of truth. With simplified supplies selected, the route network is intentionally abstracted by the game, but the engineer still needs carried stores.

### The bypass has an exit

Sweeny and Veatch are the suggested ferry wing. Other Federal formations keep their existing objectives. The planner distinguishes the two local banks on the native neighbor graph. A supported approach to the ferry cannot route through one of the Resaca spans; from the open deck the planner points toward **Calhoun’s rail approach on the south bank**, not back toward Resaca. An already crossed division is not assigned the ferry again. The planner still gives way to stock local fighting and withdrawal; it cannot grant an illegal move. Calhoun is a waypoint, not a new victory condition or depot. Atlanta remains the campaign objective.

### The crossing changes on the map

The original pontoon has separate boat hulls under a timber deck, unlike the permanent spans. It appears on the existing river terrain when the native bridge flag is opened and disappears if the span is cut again. The proof is an offline compositing of the shipped sprite and atlas, not a Steam capture.

### Verification

[54 offline checks](BRIDGE-TRAINS-CHECKS.txt) cover both 0.6.7 native maps, both approach and exit stages, closed/open ferry, refusal to propose a repeat crossing, the four SDK method signatures, the supply acceptance rules and the existing rail cut. Both new DLLs compiled against the pinned SDK. Steam launch, the in-game repair button and multi-turn AI behavior have not been tested live.
