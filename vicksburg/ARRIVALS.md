# Vicksburg 0.5 · The Reinforcement Roads

The 1863 Campaign now routes all 27 scheduled reinforcements through actual points on the operational map. This changes campaign play for both player and AI. It does not add formations or make them available earlier.

**Federal arrivals.** A wave tries its own landing first, then the other Federal landing, then Grand Gulf if the Union holds it. A wave uses the depot hex or a friendly open hex connected by a registered road or rail edge. Grant's old inland start was outside the landing gate; his headquarters now goes through Federal Landing Stores like the other scheduled formations.

**Confederate arrivals.** Johnston and the northern relief formations assemble at Canton or Jackson. Gregg can still enter on the Crystal Springs road. If an eligible entry and its approaches are held or blocked by the opposition, the formation waits off-map. Retaking a valid site or clearing an approach allows the original arrival event to retry rather than losing the formation permanently.

**Dispatches.** Each player sees reports of their own scheduled formations waiting or coming onto the board, not opposing plans. The new return is in addition to the game's ordinary arrival notifications.

**Rules and limits.** The native event still creates and assigns every unit. It keeps its original date and preferred slot in saves, even when it uses a fallback. The patch does not force pregenerated battles, spawn units on a captured or occupied hex, or conjure alternate roads. The source scenarios, siege magazine, graphics and the separate Assaults maps are unchanged. Already processed events in a save are not replayed.

## Install
For 0.4 with HarmonyCore enabled, close Hex of Steel and merge the update's `ANA-Vicksburg` folder into your installed version. This replaces only `Libraries/Ana.VicksSiege.dll`. Keep the other four DLLs and both atlases. For a clean install, use the full 0.5 package, following [Start here](README.md).

## Verification
162 managed checks covered the actual road network, both sides' diversion and hold rules, all 27 arrivals and a 70-round scheduling simulation with closures and reopenings. Independent read-back matched all 54 native arrival records across the two Campaign variants to the new manifest. The mod built against the pinned official SDK with zero warnings. This is **not a played Steam campaign**. Next live checks: block a Union landing, deny Canton, open the alternatives, and save/reload around each transition.
