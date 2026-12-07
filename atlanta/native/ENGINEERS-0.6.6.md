# Atlanta 0.6.6 · Engineers and bridge trains

Two small engineering details join the May 7 starting forces: a **1st Michigan Engineers detachment** in the Chattanooga area and **Presstman’s engineer detachment** near Dalton. The sizes and exact setup hexes are game abstractions, not claims that full regiments assembled there on that day. The [NPS Michigan unit history](https://www.nps.gov/civilwar/search-battle-units-detail.htm?battleUnitCode=UMI0001RE) documents the regiment's work around Chattanooga, and the [NPS Confederate order of battle](https://www.nps.gov/kemo/learn/historyculture/confederate-order-of-battle.htm) and [Official Records](https://www.civilwar.com/battles/987-official-record/series/volume/campaign/the-atlanta-campaign-part-v/219480-930-series-i-volume-xxxviii-v-serial-76-the-atlanta-campaign-part-v.html) identify Presstman and the army's engineer battalion.

## The editor does the bridge work

- Both squads use the normal **Engineer** unit category and the real **Blow Up / Repair Bridge** action. Move the detail onto one of the five standing bridge hexes. The native toggle costs an action point and changes the native bridge state, not just the artwork. On the three rail bridges, that interrupts or restores the registered through route. Depot stock still depletes or recovers under the existing rules rather than refilling immediately.
- The damaged span uses the stock Unity sprite naming convention and its own broken-deck art. Roswell remains a ford; it is not a bridge to demolish. No new rail-laying mechanic or freely placed crossings were added. Engineers cannot capture objectives and are not an infantry division.
- The native movement highlight and the separate route solver disagree on broken spans: the first accepts engineers, the second can reject them as if they were ordinary ground troops. A narrowly scoped Harmony fix lets the two details plot a path **ending** at an already-highlighted, registered bridge worksite. It restores the broken status before actual movement, does not open an intermediate span, and does not grant general river movement.
- **HarmonyCore** steers an AI engineer toward a nearby, observed, damaged registered crossing when it has a friendly approach and no observed immediate pressure. It uses only reachable stock moves, can abandon unsafe work, and relies on the game's own AI repair action once on site. It does not make the AI demolish bridges automatically.
- Supplied and entrenched engineer details can finish an approved fieldwork sector on their first qualifying dawn. Ordinary infantry still has to hold through two consecutive dawn checks. This extension reuses the existing fieldwork ledger.

The two support chits have original bridge-tool insignia and the same compact metal treatment as the other formations. This creates a native engineering job rather than adding a custom engineering menu.

## Install and verification

Apply the cumulative updater over the Atlanta **0.6.4** full build or the **0.6.5** update. Start a fresh campaign for the starting engineer details. Keep HarmonyCore and Complex Supplies on for the rail ledger and specialist planning. The built-in bridge button and unit category are native.

Both authored scenarios were read back through the official SDK. The native menu and AI bridge entry points were checked, as were the unit category, intact/destroyed state and restoration on all three rail crossings, existing ford, six dated arrivals and retained campaign state. This is not a client click-through or a live campaign balance test.
