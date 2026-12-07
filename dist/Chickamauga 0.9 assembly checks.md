# Chickamauga 0.9 package acceptance

Tested from the seven pinned ZIPs. The current set includes the newer Field Logistics saves, not the old Painted Atlas core saves. No native game files, Workshop binaries, HarmonyCore or SDK are in the payload.

- Full and Native passed independent Python and PowerShell assembly; all 247 Full / 242 Native mod files matched byte-for-byte between assemblers.
- Both profiles have exactly two native scenarios, 114 tile PNG bindings, 111 unit PNG bindings and nine period sound clips. Full contains exactly four ANA DLLs and the registered Landscape image; Native contains none.
- Both variants keep the 0.7.1 native Bridge terrain type, two-movement-point cost, and unchanged artwork and sounds from the pinned exports.
- Re-running into existing output was refused; replacing one pinned ZIP with corrupt bytes was refused before staging. Ready files were left unchanged, and no partial install was published.
- PowerShell verification used 7.4.19 on Linux with the same script shipped for Windows. The Windows Steam client was not available for this pass. No live balance, targeting, plug-in coexistence or in-game audio claim is made. The existing client playtest issue and its older results are separate evidence.
