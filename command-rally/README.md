# Chickamauga · Command Rally

[Download the Command Rally updater](../dist/Chickamauga%20Command%20Rally%20-%20Updater.zip)

Brigades now have a reason to spend a quiet turn with their own division. In either local Chickamauga scenario, eligible infantry receives up to **8 extra morale** at the start of its next turn, after the stock recovery. It must have carried supplies and spent the previous cycle without marching, swapping, firing, or being attacked. Its own operational divisional HQ must be within native command range; an unrelated HQ cannot substitute. The same rules apply to AI and player formations.

The additional recovery tops out at 65 morale or the unit's normal strength-based ceiling, whichever is lower. It never subtracts morale from a unit already above 65, and it does not restore personnel, supplies, ammunition, or actions. If the game's morale setting is off, there is no extra recovery. The friendly brigade's existing hover card shows **In command** or **Out of command**. That status describes the HQ relationship, not a guarantee that all recovery conditions are met.

## Install

Use the local 35 × 30 Chickamauga 0.9.1 scenarios with HarmonyCore. Close Hex of Steel and merge the updater's `A-Nation-Asunder` folder into the installed mod. It replaces only `Libraries/Ana.FieldRules.dll`, preserving the earlier coordination, marching exertion, supply, and arrival rules. Leave `Ana.FieldFire.dll` (Battery Drill) and `Ana.Landscape.dll` (Roadbook) in place. No save conversion is required. Restore the prior Field Rules DLL to roll back.

## Verification

Built against the current pinned developer SDK with zero compile errors and the existing SDK framework-reference warning. The [26 offline checks](CHECKS.txt) include actual native distance calculations, assignment and HQ health, quiet-turn eligibility, morale caps and existing Field Rules. Windows Steam behavior and balance remain unverified. Suggested client check: compare two equally demoralized brigades on a quiet turn, one inside its assigned radius and one outside it. Then move the first brigade or have it take enemy fire: it should receive only normal recovery the following turn.

Build the Field Rules project in Release with `-p:HosSdkReferences=SDK_LIBRARIES`, then run:
```sh
dotnet run --project command-rally/tests -c Release -- \
  SDK_LIBRARIES Optional-Harmony/FieldRules/bin/Release/netstandard2.1/Ana.FieldRules.dll
```
