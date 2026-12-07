# Vicksburg 0.7 · The Quartermaster’s Return

The Confederate player now gets a useful siege dispatch without opening a new screen. While isolated, the city reports how long current stocks should last at the current garrison strength. When a convoy road opens, it names the reachable friendly depot and estimates how much longer the garrison will remain on short rations if the route holds. If the route switches to another depot, the report updates. It does not reveal hidden enemy positions or guarantee future deliveries.

> Convoy road open from Jackson. Magazine: 6/42 loads. Short rations for about 3 more days if the road holds and strength is unchanged.

The dispatch appears at the first daily check on entering or resuming the campaign, on a meaningful change, and in the weekly return. Only the Confederate player sees it. The road and supply rules, save ledger, reinforcements, and both boards are unchanged.

## Install
With Hex of Steel closed and the 0.6 conversion and HarmonyCore already installed, merge the update's `ANA-Vicksburg` folder into the installed mod. This replaces only `Libraries/Ana.VicksSiege.dll`. For a clean install, follow [Start here](README.md).

## Verified
The plugin builds against the pinned game SDK. All 182 managed checks passed, including a failed route, a reachable named depot, the forecast during rationing and the distinct loss-of-city dispatch. All four native scenario files are byte-identical to 0.6. This is not a Steam playtest.
