# Hood Strikes North 0.7.3: Field Desk polish

Four new opening briefs identify the deciding hex and deadline, the opening line, and one reserve or maneuver choice. The optional Spring Hill wagon return (Toward Franklin) is still a report, not a victory trigger. No gameplay or roster settings are changed.

The Field Orders panel now quotes the regular HP resupply action for a friendly, settled selected counter. The quote reads the native heal amount, manpower cost and cash cost, and shows shortages or a supply/action restriction. It is read-only: no separate budget, command point, or action is used. Patrol and reserve-ammo entries are unchanged.

## Reproduce

Use the [Field Edition build baseline](../spring-hill/README.md) with the [0.7.2 replacement costs](../manpower/README.md) applied. Copy this directory's changed source files into the staged source tree. Build Orders/Runtime.csproj and copy the resulting HSN.FieldOrders.dll to the mod Libraries folder. Re-run the two scenario compilers and update the staged manifest. Use `dotnet run --project DeskTest -c Release` for the nine readout cases. `HSN_072_BASE` points at the parent directory of an untouched 0.7.2 mod folder; `python3 verify_update.py` checks the four new scenarios and packages only the changed files. Install over 0.7.2 using UPDATE FROM 0.7.2.txt.

SDK build and offline save checks passed. Live Steam UI placement and behavior are not yet verified.
