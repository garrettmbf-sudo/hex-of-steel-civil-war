# Vicksburg native 0.2 · The Siege Line

**0.5 update:** The entry rules below describe 0.2. [The Reinforcement Roads](ARRIVALS.md) extends them to all scheduled arrivals on both sides.

This update builds on the two native maps in 0.1 without changing their hexes, roster, or victory targets. Install the **full HarmonyCore profile** to enable it. The no-DLL build and the 450-yard Assaults scenario retain their prior rules.

## Cut the roads or keep a way out

Vicksburg's city magazine starts with **42 loads**, a game value, not a historical ration estimate. At each campaign daybreak the engine checks the actual road and railroad connections from the city to any friendly rear depot. Destroyed crossings, hostile control and occupied route hexes block passage. One cut junction does not count as a siege if there is another usable route.

A larger isolated garrison eats up to three loads per day. The fortified district covers the city and friendly land within three hexes. Supply issue falls while cut off and stops when the magazine runs dry. Being short of rations reduces morale; it does not delete brigades or force an automatic surrender. Units that withdraw from the district are no longer charged against the city. If a convoy route reopens, stock returns gradually, not all at once. Losing the city loses the stock; recapturing it alone doesn't refill the magazine.

Use **Complex Supplies**, with infinite ammo and fuel off, to see the graded native resupply. The Confederate player receives a brief dispatch when the line changes, stocks cross a threshold, and at the weekly report. The Union player does not get the private ration count. At the timed assessment, the field return reports the city holder, recorded isolation, and surviving Confederate game strength near the city and outside it. This is not a headcount, and surviving outside the city does not override the native victory result.

## The landing doesn't have to stay at Bruinsburg

Eligible existing Federal reinforcement waves try their intended landing first. If it is unavailable, they can use another friendly registered landing, including Grand Gulf **only after the Union controls it**, or a free adjacent friendly dry hex. If all eligible entries are blocked, the wave waits. It does not appear under enemy occupation, move inland for free, duplicate, or spend its scheduled one-shot event while waiting. The Confederate reinforcement gate is unchanged. Johnston's arrival does not open a convoy route on its own.

## Install

- **New installs:** Use the full **Vicksburg 1863 - Native Mod 0.2.zip**, follow START HERE, and enable HarmonyCore and all four ANA Vicksburg modules.
- **Already have 0.1 and HarmonyCore:** With the game closed, copy `Optional-Harmony/Libraries/Ana.VicksSiege.dll` from the small Siege Line Update into `ANA-Vicksburg/Libraries`. Keep the three original Vicks DLLs.
- Start a fresh campaign to track the siege from April 30. If you resume a 0.1 campaign, the first update begins a new magazine ledger; earlier history is not reconstructed. From then on the record lives in the normal native save. Removing the DLL disables the siege rules without changing the scenario's saved map and units.

## Evidence

The 43 managed checks use the official authoring SDK and the actual 385-node campaign corridor graph. They cover all four possible rear depots, loss and reopening of routes, day-by-day rationing, landing selection, and a native event serialization/reload round-trip. All four original scenario files are retained byte-for-byte. Neither the Steam plugin interaction nor a live 70-round balance pass has been verified. First live case: cut the three immediate exits for several rounds, reload a short-stock save, reopen one route, and then confirm another arrival was deferred or landed at the newly available wharf.
