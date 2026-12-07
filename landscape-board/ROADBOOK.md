# Chickamauga · Roadbook

[Download the Roadbook updater](../dist/Chickamauga%20Roadbook%20-%20Updater.zip)

The painted Chickamauga board now helps you plan a move. The existing tile panel names places such as Kelly Field or Snodgrass Hill and identifies registered road segments. Select a friendly brigade at a junction to see its road names; a landmark on the same tile takes priority in the concise display. Movement and protection remain visible in the native fields.

Choose a brigade and hover over a destination with the game’s movement-path preview enabled. For a fully visible, ordinary plotted route, the tile panel shows distance in hexes and total **base** movement cost beside the brigade’s available points. For example, three entered hexes with costs of 1, 1 and 3 show **3 hex · 5 base MP / 6 available** for a unit with six points. The starting hex is not counted. This is not a promise that a brigade will arrive with a point to spare: the stock engine still handles enemy control, special movement and actual deductions. If the path goes through fog, destroyed crossings or unsupported river movement, no estimate is added.

Road names describe the existing scenario network. No road edges, terrain statistics, bridge rules, fog, AI, art or saves are altered.

## Install

With Hex of Steel closed, merge the archive’s `A-Nation-Asunder` folder into the existing local Chickamauga 0.9.1 Registered Ground or Diorama Ground install. HarmonyCore is required. The archive replaces only `Libraries/Ana.Landscape.dll` and includes Terrain Lens; no need to install that updater first. Keep your current art. Restore your prior DLL to roll back. In the game, enable tile information and movement-path preview for the full readout.

## Verified offline

- Generated from the pinned registered map: nine road chains, 158 consecutive adjacent links, 151 unique road hexes, and 11 landmark captions.
- SDK build passed with zero errors and the existing framework-reference warning. The tests check the generated names and junctions, all 1,015 playable hexes and four crossing hexes, route summary formatting, native UI signatures and scenario scope.
- No Windows Steam session was used. Panel fit and rendering in the live client remain unverified.

Regenerate `src/RoadbookData.cs` with `python landscape-board/tools/build-roadbook.py tools/Data/Chickamauga.json landscape-board/src/RoadbookData.cs`. Run the [Terrain Lens SDK checks](TERRAIN-LENS.md#verification) against the resulting DLL.
