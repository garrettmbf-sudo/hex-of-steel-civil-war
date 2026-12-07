# A Nation Asunder · Vicksburg 1863 for Hex of Steel

**Native private test build 0.7.** No browser game and no stock or commercial game artwork. Both armies are playable; the other uses Hex of Steel's native AI.

**[0.11: Transport Atlas](TRANSPORT-ATLAS.md)** separates roads from tracks in shared corridors and adds a smaller atlas for GPUs capped at 4,096px. [Update over 0.10](dist/Vicksburg%200.11%20-%20Transport%20Atlas.zip) · [Railroad and Big Black preview](Vicksburg%20-%20Railroad%20and%20Big%20Black.jpg). No new campaign or save required if you already started on 0.10.

**[0.10: River and Bluffs](RIVER-AND-BLUFFS.md)** corrects the Campaign's native and painted Mississippi bend, and reworks the bluff city and regional atlas. [Campaign updater](dist/Vicksburg%200.10%20-%20River%20and%20Bluffs.zip) · [Port and bluffs](Vicksburg%20-%20port%20and%20bluffs.jpg) · [Regional campaign map](Vicksburg%20-%20Regional%20Campaign%20Map.jpg). Install over 0.9 and start a new Campaign.

**[0.9: Continuous Ground](CONTINUOUS-GROUND.md)** repaints both maps in the Chickamauga terrain style. [Assaults terrain](dist/Vicksburg%200.9%20-%20Assaults%20Terrain.zip) · [Campaign terrain](dist/Vicksburg%200.9%20-%20Campaign%20Terrain.zip) · [Optional ten-counter trial](dist/Vicksburg%20-%20Ten%20Named%20Counter%20Trial.zip). Install over 0.8.

**[0.8: The Readable Map](READABLE-MAP.md)** is a visual test upgrade over 0.7: HD terrain, larger upright chits, restrained overlays and an opt-in north-up camera. [Upgrade from 0.7](dist/Vicksburg%200.8%20-%20Readable%20Map%20Update.zip).

**[0.7: The Quartermaster’s Return](DISPATCH.md)** names the open supply depot and forecasts shortage or recovery. [Download 0.7](dist/Vicksburg%201863%20-%20Native%20Mod%200.7.zip) or [upgrade from 0.6](dist/Vicksburg%200.7%20-%20Quartermaster%20Update.zip).

**[0.6: The First Convoy](RELIEF.md)** makes relief gradual: reopening a road starts deliveries but does not immediately feed an exhausted garrison. [Download 0.6](dist/Vicksburg%201863%20-%20Native%20Mod%200.6.zip) or [upgrade from 0.5](dist/Vicksburg%200.6%20-%20First%20Convoy%20Update.zip).

**[0.5: The Reinforcement Roads](ARRIVALS.md)** sends both sides’ scheduled formations through friendly landing or muster roads. [Download 0.5](dist/Vicksburg%201863%20-%20Native%20Mod%200.5.zip) or [upgrade from 0.4](dist/Vicksburg%200.5%20-%20Reinforcement%20Roads%20Update.zip).

**[0.4: River to the Redoubts](CAMPAIGN-ATLAS.md)** gives the full 2,000-yard Campaign board a continuous relief atlas with separate road, rail and water art. [Download 0.4](dist/Vicksburg%201863%20-%20Native%20Mod%200.4.zip) or [upgrade from 0.3](dist/Vicksburg%200.4%20-%20Campaign%20Atlas%20Update.zip).

**[0.3: The Bluff Atlas](ATLAS.md)** adds one continuous, registered 450-yard battlefield texture for the two Assaults scenarios. [Download 0.3](dist/Vicksburg%201863%20-%20Native%20Mod%200.3.zip) or [add the atlas to a 0.2 install](dist/Vicksburg%200.3%20-%20Bluff%20Atlas%20Update.zip).

**[0.2: The Siege Line](SIEGE.md)** adds a finite magazine, blockade and relief routes, alternate Union landings, and a field-army return. [Update your existing 0.1 install](dist/Vicksburg%200.2%20-%20Siege%20Line%20Update.zip) or [download 0.2](dist/Vicksburg%201863%20-%20Native%20Mod%200.2.zip).

## Play

1. Download **Vicksburg 1863 - Native Mod 0.7.zip** and extract it. In Hex of Steel open the local MODS folder, then close the game before copying `ANA-Vicksburg` into it.
2. Enable A Nation Asunder • Vicksburg 1863. For the first test, **disable Chickamauga and other faction mods**. Both ANA titles use the same faction keys, and simultaneous activation is not verified.
3. For the full conversion, separately enable [HarmonyCore](https://steamcommunity.com/sharedfiles/filedetails/?id=3574617535) and copy the five DLLs under `Optional-Harmony/Libraries` into `ANA-Vicksburg/Libraries`. The unpatched native scenarios remain available without them.
4. Open Custom Scenarios. Choose **Campaign** or **Assaults**, then **Union** or **Confederate**. Start fresh. Use Complex Supplies with infinite ammo/fuel off; leave native rail transport enabled if you want to test rail transfer. No old Chickamauga or browser saves are imported.

## Campaign · River to the Redoubts

This is one continuous, 4,599-hex operational map, not a sequence of battle restarts. It starts **April 30, 1863**, with the first Union troops ashore at Bruinsburg, and gives both armies 70 daily rounds through **July 8** unless stock victory rules end it earlier. It runs from the west-bank staging area to the east-bank landing, Port Gibson, Raymond, Jackson, Champion Hill, Big Black and Vicksburg. It covers the decisive inland operation and siege window, **not** the earlier canal attempts or ship combat. Native combat happens where the two armies meet, not in scripted historical battles.

There are 21 opening counters and 27 dated follow-on entries on the same map. Occupied or enemy-held entry hexes defer an arrival with the optional rules enabled. Johnston's later forces arrive outside the citadel and must travel and fight on the board; they do not automatically relieve Vicksburg. Seven capturable supply sites give finite-cost resupply and daily receipts. Control of the city remains the native victory test. With the 0.2 siege add-on enabled, the final report also records the fate of the field army and surviving garrison separately. Native purchases and research are disabled. The finite magazine and the road network matter, but there is no automatic surrender.

## Assaults · brigade battle

The separate **450-yard** map keeps 2,850 registered geographical hexes, all nine named works, 31 connecting works hexes, and the May 18 opening. It fields 37 maneuver formations, 15 batteries and 15 headquarters. Brigades have native terrain cover and starting entrenchment where deployed in the works. The battle has 20 **abstract** rounds, not 20 days or verified hourly turns. Separate unit names and covers are modeled; on-map command art is representative, not a set of verified officer likenesses. The tactical map **does not load or write back** campaign positions or casualties.

## Full profile

- **Vicks Atlas:** continuous relief at both scales. The Assaults retains the historical city trace and works; the Campaign illustrates the existing 2,000-yard transport graph. No authored hex or game rule changes.

- **Vicks Siege:** campaign-only finite stores, blockade and staged relief, two-sided reinforcement roads and a field-army return.

- **Vicks Desk:** the Chickamauga-style engraved icons and era cleanup, native input controls, and a deadline fix that judges objective control from either player's perspective.
- **Vicks Rules:** local scenario only. Named brigades in Assaults can benefit from their own active and nearby commander, not a neighboring division HQ. Army-level command on the Campaign map does not apply this brigade bonus. Also adds retry gates to the existing campaign arrivals.
- **Vicks Fire:** a battery fires from where it is, within its configured native range. Moving or swapping guns uses their deployment for that activation, including supporting fire. Crests and woods can obstruct two-hex tactical fire; one-hex operational artillery is an abstraction. The modules do not ship a different AI.

The tactical artwork and registration reuse our standalone Vicksburg Foundry. The operational prep creates a new UTM grid at **2,000 yards**, not an enlargement of the 450-yard map and not a splice of the old commercial-reference panels. Modern USGS 3DEP supplies heights; the wider river alignments and connections are generalized at this scale. The local tactical period shoreline and work traces use [Fendall](https://www.loc.gov/item/99447421/) and [Comstock](https://www.loc.gov/item/2007629504/). The larger campaign corridors are modeled from the [1863 Vicksburg–Jackson map](https://www.loc.gov/resource/g3984v.cws00117/) and [NPS campaign chronology](https://www.nps.gov/vick/learn/historyculture/campaign-for-vicksburg.htm). Opening strength and arrival days are scenario estimates, not authenticated morning returns. The boards and sky-free counter illustrations use existing project tiles and reusable role paintings, not Workshop or publisher art.

## Verified versus still open

The official [authoring SDK](https://github.com/acorsicanfrog/Example-Mod-Harmony/tree/c8895ff16f10d4131004b60fc0251f8e6cc28190) and independent NRBF read-back checked the four native saves, date intervals, unit uniqueness, both sides, all declared assets, deployment and reinforcement coordinates, objective outcomes, bridges and supply eligibility. The network audit reached every inland campaign objective from Bruinsburg, traced the railroad from Vicksburg to Canton, and found no Big Black land route after all three registered crossings were removed. Managed rules checks exercised 32,614 directed tactical sight lines, blocked arrival fixtures and the four exact map scopes.

**Not yet verified:** a Windows Steam install, patch coexistence, AI balance, or a played campaign from landing to verdict. The map plates are drawn from the native export and are **not** Steam screenshots. Next acceptance run: both sides launch, one crossing move, one rail transfer, one blocked arrival/retry across save/reload, one entrenched and screened gun engagement, then a full campaign and its ending.

## Developer reproduction

The private **Vicksburg 0.1 source.zip** contains the authored geographical inputs and base conversion tools. The repository’s `siege/` directory contains the new code and 0.2 managed tests. Extract it alongside the native package, then copy the package's `ANA-Vicksburg` directory to `A-Nation-Asunder` within the source checkout before rebuilding. Use Python 3 with Pillow, NumPy, SciPy and pyproj; read-back uses nrbf 0.1.2. Build native maps with `dotnet run --project tools/NativeCompiler/Build.csproj -c Release -- PATH_TO_SDK_LIBRARIES PATH_TO_SOURCE_ROOT`; then run `python source/verify.py`. Build each optional plugin with the pinned SDK references using `dotnet build -c Release -p:HosSdkReferences=PATH_TO_SDK_LIBRARIES`. Nothing in these downloads redistributes Hex of Steel binaries or HarmonyCore.
