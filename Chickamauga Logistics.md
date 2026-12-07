# Chickamauga · Field Logistics update

Install over the [seam-corrected Painted Atlas 0.8 build](dist/Painted%20Atlas%200.8%20seam%20fix.md). Compatible with the Landscape Board and Field Desk add-ons. This update changes the two native scenarios and ships an optional Field Rules update; it does not replace any terrain or counter artwork.

- **Supply now has a rear area.** Each army starts with finite stores and has two marked, capturable wagon parks. Native engine receipts of 94 per round for the Union and 85 for the Confederacy apply while each army holds both of its own parks. The captor doesn't inherit the losing side's recurring receipts. This is an abstract play balance, not an 1863 accounting claim.
- **No new victory quota.** Rossville Road remains the timed objective; the original 11 named battle objectives and their priorities have not changed. The four logistics points use stock reinforcement/depot markers and are not new primary or secondary objectives.
- **Reinforcements have to get in.** The optional updated Field Rules extension defers due arrivals at occupied or hostile locations. It does not relocate them, advance their dates, or consume the pending event. After the hex opens, the existing stock one-shot arrival is eligible on a subsequent round.
- Existing map files, 22 commanders, terrain and two-movement-point bridge rules remain compatible with the optional Landscape Board. The art add-on cares about the board coordinate system, not the new supply labels.

## Install

1. With Hex of Steel closed, back up the existing `A-Nation-Asunder/Maps` folder. Merge the provided `A-Nation-Asunder` folder into the local MODS folder and replace the two Chickamauga scenario files. Start a **new** scenario of either side; old saves retain their existing supply setup.
2. In the game, use **Complex Supplies** if you want road tracing and distance to matter, and leave infinite ammo and fuel off. Basic Supplies still uses the finite opening stores and native resupply costs without tracing road distances.
3. For the new arrival guard and the existing optional command and marching rules, use HarmonyCore and copy `Optional-Harmony/Libraries/Ana.FieldRules.dll` into `A-Nation-Asunder/Libraries`. If this optional DLL is already installed, replace it, not the Field Desk or Landscape DLLs.
4. To revert, remove or restore the updated Field Rules DLL and restore the two backed-up scenario files. Existing Steam saves are not edited.

## Verification and limitations

The SDK recognized the four native supply sources for friendly ownership only. The audit verified opening stores, depot markers and receipts in both native saves; major objectives, active units and arrivals are unchanged. An offline opening route model found a depot route for all 78 on-map formations and HQs. The SDK/reflection tests passed the optional gate's blocked, occupied, not-yet-due, open and already-processed cases. Successful runtime spawning, actual resupply, costs under AI play and battle balance have not been retested inside the Steam client.

Rebuild from `tools/Data/ChickamaugaLogistics.json` plus the registered `Chickamauga.json` board using the existing NativeCompiler. The included SDK checks and independent route report specify exactly what was established.
