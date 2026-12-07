# Atlanta 0.5 — Campaign Return

The default result is still the native Hex of Steel result: **hold Atlanta at the campaign deadline**. Atlanta is no longer the map's sole primary victory point. The stock engine can end a scenario when one side holds every primary objective, so giving Atlanta that flag could bypass the deadline and the chance to counterattack. It remains an objective in the explicit hold-at-the-deadline list, and the remaining depot victory points are unchanged. Complete control of every victory point can still end the scenario under the stock rules.

## What you get at the end

The stock victory or defeat panel appends a campaign return that reports:

- **Control:** who owns Atlanta, how many mornings each side held it, and the first observed Federal occupation. A recapture retains the prior record but resets the uninterrupted hold.
- **Communications:** the actual Chattanooga-to-Atlanta connection for the Union and the two separate Confederate feeds through Stone Mountain and Lovejoy. The record counts only observed mornings when the Confederacy held Atlanta with both routes cut.
- **Fighting condition:** ready and active formations, reserve formations, field strength relative to its measured peak, and depots held. A ready formation has at least 55% strength, ammunition remaining, and at least 35% supply and is neither embarked nor in rail transit. Headquarters and mobile depot counters are excluded. Strength is in game points, not an estimate of killed, wounded, or captured men.

A supplied Federal occupation with its army intact reads differently from a last-day foothold or a depleted victory. A Confederate hold while cut off reads differently from a supplied defense. Those are descriptions of the result, not a replacement victory score. If the campaign ends early, the panel notes that it is describing the military position, not the cause of the result.

The morning journal is stored in the native save as an inert event. It does not invent unobserved days after a gap. A version or parsing mismatch leaves the history unavailable rather than creating a new story. Fields are temporarily inserted into the native end panel and restored immediately, so the full opposing situation isn't added to a briefing if the player continues after the ending.

## Install and verification

Extract **The-Gates-of-Georgia** into Hex of Steel's Mods directory and enable it with HarmonyCore. Replace the older Atlanta folder. Choose **GOG - Atlanta 1864 - Campaign Return Preview - Union** or **Confederate**. Start a new scenario to get the deadline configuration fix. The stock deadline fix is in the save itself; the detailed campaign return, operations goals, and depot ledger require HarmonyCore. For depot logistics, enable Complex Supplies and disable infinite ammo/fuel.

Both native saves and the authored DLL build against the pinned official SDK. **372 offline checks** cover three complete 135-round campaign histories, a late capture, a recapture, interrupted observations, journal round-trips, different grades for the same objective result, one-line and two-line isolation, and stock panel text preservation. The native compiler asserts there are no sole-primary early-win flags and checks the explicit deadline outcome on both sides. No live Steam UI or gameplay run was performed.

Build steps and inputs are the same as [0.4 Operations](OPERATIONS.md). The current release remains a development preview; it doesn't add an Atlanta siege subsystem or a nationwide political outcome.

