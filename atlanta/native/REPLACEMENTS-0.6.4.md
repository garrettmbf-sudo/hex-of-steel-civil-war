# Atlanta 0.6.4 · Finite replacements

An open supply line is necessary but no longer sufficient to restore a depleted unit. Normal Hex of Steel recovery still needs supply, credits and action points. The mod now gives each army a finite native manpower balance to spend on restoring strength. Ammunition resupply and the six existing dated reinforcement formations are separate.

| Side | Opening reserve | Eligible weekly receipt | Campaign maximum |
|---|---:|---:|---:|
| Union | 4,800 | 250 | 9,550 |
| Confederacy | 2,600 | 125 | 4,975 |

These are **game manpower points, not historical headcounts**. An ordinary unpromoted infantry division costs about 100 points per restored strength point; the game uses its existing calculation for other arms and for experienced formations. At that baseline, the opening pools are worth 48 and 26 infantry strength points. The full allowances aren't guarantees or proof of balance.

- The 19 weekly slots start on round 8. Union receipts require Chattanooga; Confederate receipts require either Lovejoy's Station or Stone Mountain. The relevant rear entry must be friendly with intact rail. Losing it forfeits that week's receipt, and recapture does not pay missed slots. These are rear-area entries into a common pool, not teleportation of men to an isolated unit. The stock local supply check remains decisive for each formation.
- A unit can take a partial refill when it cannot afford the full stock replacement. It cannot turn an unaffordable healing action into a free ammunition refill. The normal ammunition action is unaffected.
- Under HarmonyCore, ordinary daily manpower growth and the game's stock refund on unit destruction are suppressed for these two Atlanta armies. The spendable bank is still the native manpower balance. The save records only which weekly slot has been processed, preventing a reload or repeated turn callback from paying it again.
- The initial camp strengths, reinforcement identities, rail supply, Roswell ford and all 43 counter graphics remain intact. No unit purchases or instant new formations were added. The opening now also writes the intended native settings into the save rather than relying on the game’s current defaults.

## Install

Replace the **The-Gates-of-Georgia** folder in Mods and start one of the two **GOG - Atlanta 1864 - Campaign Return Preview** scenarios. Keep **HarmonyCore**, **Manpower**, **Finite Manpower**, and **Complex Supplies** on. Start a fresh campaign for the new reserve and unit costs. Old campaign saves do not acquire the replacement ledger automatically. Without HarmonyCore the scenarios use stock manpower behavior, including the game's normal growth and refunds, rather than the bounded Atlanta schedule.

## Verification

The two packaged maps were read back against the official SDK. The checks cover distinct native reserves and cash budgets, actual stock infantry prices and partial recovery, duplicate receipt prevention, lost entry points and the full 135-day ceiling. Existing offline checks remain in place. No Steam client campaign, competitive balance or long-run AI replacement economy was certified.

Stock background: [Hex of Steel official manual](https://hex-of-steel.fr/pdfs/manual.pdf#page=64).
