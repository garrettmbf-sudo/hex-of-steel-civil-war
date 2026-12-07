# Refit Priority · AI update for Atlanta 0.6.4

Hex of Steel sends eligible units through its supply routine one at a time. With finite replacements, that order can let a routine top-up spend the manpower a badly depleted division was about to need.

The updated Atlanta rule asks one question before an **AI** formation takes a non-urgent refill: **would that spend make a currently payable, critical field refit unaffordable?**

- Critical means a living infantry, cavalry or artillery formation at **half strength or below**. The other unit needs to be on the board, out of reserve and transport, have the action points to refit, and show supply in the stock game. Refitting it must fit the current roster's funds and replacement pool. The estimate allows for any ammunition or autonomy costs that the stock AI would pay before healing.
- If both are affordable, both may refit. If no critical refit is eligible, stock behavior continues. Two critical formations do not block each other. The AI receives no extra money, recruits, information or action points. The rule does not reposition units or manipulate stock recovery from weak supply.
- Human orders, the 19 weekly receipt slots, initial manpower, transport and all map and counter artwork are unchanged.

## Install

First use the [Atlanta 0.6.4 full ZIP](../dist/Atlanta%201864%20-%20Finite%20Replacements%200.6.4.zip). With the game closed, apply this patch to the same Mods directory and replace `The-Gates-of-Georgia/Libraries/Gates.Arrivals.dll`. No new map download or fresh start is needed for an existing 0.6.4 save. Keep HarmonyCore, Manpower, Finite Manpower and Complex Supplies enabled. Back up an in-progress campaign before replacing the DLL.

## Verification

The new tests check the order in both directions: with 250 points left, a 100-point routine refill doesn't preempt an eligible 200-point critical refill. With 300 points, both can proceed. Tests also cover cash shortages, isolated or otherwise ineligible claims, two critical formations and zero-cost claims. The existing 0.6.4 saves still passed the native readback check. The DLL was compiled against the official SDK. No live AI campaign was run.
