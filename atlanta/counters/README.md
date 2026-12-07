# Atlanta · Command and formation counters

The 0.5 Campaign Return scenarios now have a matching optional counter pack. It can be installed with Painted Ground or with the stock terrain. This is a visual add-on: exactly 43 replacement pictures for the existing formation keys, and one optional upright-orientation DLL.

- Eight headquarters show their own archival likenesses: Thomas, McPherson, Schofield, Blair, Johnston, Hardee, Hood and Polk. The photographs were cropped and hand-toned without altering faces or inventing uniform details. Polk retains the ecclesiastical dress visible in the original. See the [source and crop register](portraits.json).
- The 28 infantry, three cavalry and four artillery counters use team-owned role illustrations: an infantry firing group, a complete mounted trooper, or a gun and crew. These are representative figures, not individual likenesses. Art was selected and fitted inside a restrained rounded metal frame.
- The lower strip names the division or commander; the upper strip gives the actual army or corps. **Army of the Tennessee** and **Army of Tennessee** are never treated as interchangeable. Native strength, status, movement, facing and hitbox remain intact. No stat is baked into the art.
- With HarmonyCore enabled, GOG chits stay upright on the two 0.5 scenarios. The hook changes only the SpriteRenderer's orientation, after stock logic runs. It does not affect NATO counters, transport sprites, map editor, PBEM, multiplayer or other scenarios.

## Install

Close Hex of Steel and extract the ZIP **over the existing Atlanta 0.5 installation** in the Mods directory. Merge the folder named **The-Gates-of-Georgia**; replace the 43 named PNGs when prompted. The orientation component belongs beside the existing Atlanta DLL in its Libraries folder. Do not replace or remove the campaign DLL. Reopen the game with HarmonyCore enabled. No new save or terrain pack is required.

To undo the artwork, remove Gates.Counters.dll and restore the original 0.5 Georgia formation PNGs (re-extract the original 0.5 ZIP). If you keep NATO counters selected, the game's normal NATO view wins.

## Proof and rebuild

[See the artwork at full scale and at 64 pixels](proof/Atlanta%201864%20-%20Command%20and%20formation%20counters.jpg). It is a proof sheet, not a game screenshot. The exact 0.5 install archive and unit CSV were used to check all 43 filenames and keys, and the DLL builds against the pinned official SDK. This does not measure the final in-game scale or test the running client.

The original plotter inputs are the 0.5 opening and reinforcement tables; source photos and reproducible crop parameters are listed in portraits.json. The original Hood photo copy and gameplay illustrations come from the team's [Chickamauga art](https://github.com/garrettmbf-sudo/hex-of-steel-civil-war/tree/99b6970988c0033b802174d6f00b9a692de7637d/tools/Art). Library of Congress civilian-era and Civil War photograph records used here show no known restrictions on publication; the Hood copy uses the original public-domain source listed in the existing art credits. No Workshop artwork is included. Run make.py, then verify.py with the original 0.5 ZIP and your output. Compile Runtime/Gates.Counters.csproj with the same pinned SDK and HosSdkReferences used by the base campaign.
