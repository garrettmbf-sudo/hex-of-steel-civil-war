# Chickamauga · Battery Drill

[Download the Battery Drill updater](../dist/Chickamauga%20Battery%20Drill%20-%20Updater.zip)

A HarmonyCore gameplay update for the two local 35 × 30 ANA Chickamauga scenarios. It replaces the older Field Fire DLL and can run alongside Roadbook, Diorama Ground and the other ANA add-ons.

## What changes

The scenario’s field batteries are already marked **Move or Attack**. Native supporting fire could still bypass that choice: it clears the ordinary attack flag after firing, so the same gun can be asked to support several attacks or give support after direct fire. The add-on now reads the native movement commitment the attack routine leaves behind.

- **In battery:** an uncommitted battery can fire directly or stay ready to support an allied unit. The shot still needs native ammunition, range and the existing terrain sightline.
- **Relocating:** a battery that marched or swapped cannot support during the same activation cycle.
- **Volley spent:** when the battery fires directly or in support, it cannot fire a second support volley before its owner's next turn. Holding is what preserves the reserve shot; there is no new button or separate ammunition pool.
- **Firing in support:** the native animation may wait before it fires. Harmony holds one reservation during that wait, rechecks the shot before continuing and drops the reservation if the target dies or the gun can no longer fire. An obsolete reservation cannot carry into its next turn.

The status appears on friendly battery hover only. Enemy information, target visibility, unit statistics, AI planning, scenario maps and save schema are unchanged. The existing battery range and terrain line-of-sight rules remain in place, including independent checks on supporting fire. The reserve volley can be triggered by the first eligible enemy attack; this update does not add a manual reaction prompt.

## Install

With Hex of Steel closed, merge the archive’s `A-Nation-Asunder` folder into the existing Chickamauga mod. HarmonyCore must be enabled. Only `Libraries/Ana.FieldFire.dll` is added or replaced. Keep the prior DLL to roll back; no save conversion is required.

## Verification

The exact updater was built against the developer SDK. Six hook signatures and eight new readiness cases passed offline, along with 11,240 directed two-hex sightlines and 910 battery-range triangles. See [the check output](Battery_Drill_Checks.json). These are SDK and managed tests, not a Windows Steam client pass. In Steam, the acceptance test is to hold a visible battery through two eligible enemy attacks, confirm only the first receives support, confirm the next friendly turn refreshes availability and then repeat with a direct shot and with a prior move.

To reproduce, build `field-fire/src/Ana.FieldFire.csproj` in Release with `-p:HosSdkReferences=SDK_LIBRARIES`, then run:
```sh
dotnet run --project field-fire/tests -c Release -- \
  SDK_LIBRARIES field-fire/src/bin/Release/netstandard2.1/Ana.FieldFire.dll \
  field-fire/src/chickamauga-sight.csv
```
