# Atlanta · Painted Ground add-on

**Current terrain pack:** [Resaca Atlas for 0.6.7](../native/RESACA-0.6.7.md), with the Core Update and four optional art parts. The earlier Painted Ground archives below remain for older campaign maps.

**The painted board now plugs into both native Atlanta 0.5 maps.** It replaces terrain sprites, not the map or saved campaign. Keep the existing 0.5 Campaign Return mod and enable HarmonyCore. No new save is required for the visuals. The same names are used for 0.6.x; the art reflects the original stylized coverage and is not the 0.6 native woodland classification. Inspect a hex for its movement and cover, or disable this art layer to see the native 0.6 tile profiles.

The Dalton works, Roswell ford and completed 0.6.5 fieldworks draw over these same plates via the main mod. The three parts below are unchanged.

### Install

Download the three numbered ZIP files and extract them into the **same** Hex of Steel Mods directory, merging their common **The-Gates-of-Georgia-Ground** folder. Enable Painted Ground alongside Atlanta 0.5. The art pack holds no replacement saves, counters, AI or supply code. To revert, disable Painted Ground.

- [1 of 3 · loader and northern ground](../dist/Atlanta%20Painted%20Ground%201%20of%203.zip)
- [2 of 3 · central ground](../dist/Atlanta%20Painted%20Ground%202%20of%203.zip)
- [3 of 3 · southern ground](../dist/Atlanta%20Painted%20Ground%203%20of%203.zip)

The add-on needs desktop **DXT5 texture compression** and support for source textures **8,192 pixels wide**. If the optional layer cannot read its files or the graphics path is unavailable, it restores the native terrain rather than leaving blank hexes. The loaded texture pages amount to about 97 MiB of compressed pixel data before Unity object overhead and working memory. Startup cost and frame rate are not measured.

### What is on the board

- One continuous **6,655 × 10,067** north-up terrain source, sampled into **112 × 112** native sprite rectangles. Relief starts with USGS 3DEP, blending the detailed Dalton, Etowah and Atlanta inputs into the regional surface. These are real source pixels, not enlargement of the old swatches.
- The original Chickamauga material sheet supplies the painted woods, fields and ridge surfaces. Vegetation and small settlement marks are interpretive. Old Lake Allatoona ground is still provisional; present-day surface measurements near the reservoir were not passed off as pre-dam elevations.
- Roads and rail follow the registered native links, with junctions kept fixed and curves rounded within the hex. The Rome and Georgia railroads are included. River centerlines use the established USGS/period control; water breadth is representative at operating scale. A severed rail tile or destroyed bridge yields to the native visual state.
- The original map orientation, terrain types, hitboxes and movement remain native. No court, city block, or small tributary was newly researched for this pass.

### Proof

[Dalton and Rocky Face](proof/Rocky%20Face%20and%20Dalton.jpg) · [Resaca and the Oostanaula](proof/Resaca%20and%20the%20Oostanaula.jpg) · [Atlanta and the east railroad](proof/Atlanta%20and%20the%20eastern%20railroad.jpg) · [Whole theater](proof/Atlanta%20native%20ground%20-%20whole%20theater.jpg).

The proof images are crops from the actual downloadable art, not game captures. All **8,040** native centers and **23,747** shared boundaries were checked against the projected lattice and sprite mask. The authored DLL compiled against the pinned developer SDK. All 20 compressed bands were checked for integrity, alignment and abrupt strip joins. No live launch was performed.

### Rebuild

Use the 0.5 native preparation tool to regenerate native-maps.json and arrivals.txt. Reuse the team's original Painted-Atlas-Source.png and the [3DEP request parameters](../source/Close%20Zoom%20Inputs.md). Run paint.py with the regional TIFF first, then the north, mid and south detail TIFFs. Run verify.py on the output to generate layout.txt and check the exact substrate. Build Runtime/Gates.Ground.csproj with the pinned official SDK and the HosSdkReferences argument used by the campaign source. The Check project validates the compiled renderer hook against that same SDK without creating a Unity window.

