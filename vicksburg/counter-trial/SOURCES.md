# Vicksburg 1863 counter trial · sources and install

These ten 512×512 RGBA graphics use their exact native Keys, so no saves, AI rules, unit data or registrations are modified. For a test, back up the current matching files and merge `output/ANA-Vicksburg/Graphics/Units` into the installed mod. The assets are a visual trial and not verified live in Steam. The five formation illustrations use existing project-owned role art from the 0.1 source pack, not claims of individual uniforms. Distinct color rails, clear silhouettes, and separate name lines are deliberate. The supplied lettering is baked into the static game card, intended to work with the 0.8+ upright-counter renderer; facing behavior remains in the game logic.

Historical likenesses:
- **Ulysses S. Grant**, Brady's National Photographic Portrait Galleries, Library of Congress, [2018666428](https://www.loc.gov/item/2018666428/), digital file cwpb.06941.
- **William T. Sherman**, Brady's National Photographic Portrait Galleries, Library of Congress, [2018666487](https://www.loc.gov/pictures/item/2018666487/), digital file cwpb.07136.
- **John C. Pemberton**, Library of Congress, [2004679874](https://www.loc.gov/pictures/item/2004679874/), digital file cph.3c30838.
- **Joseph E. Johnston**, Brady's National Photographic Portrait Galleries, Library of Congress, [2018666539](https://www.loc.gov/item/2018666539/), digital file cwpb.06280. He is wearing civilian clothes in the source; no uniform was invented.
- **John S. Bowen**, anonymous period oil portrait reproduced by the Missouri History Museum, P0084-2404, [source and public-domain artwork notice](https://commons.wikimedia.org/wiki/File:John_S._Bowen,_General_(Confederate).jpg).

The monochrome records were cropped and stylized with archival tints; the colors are not documentary. Library of Congress photographs listed above are from its collections, not commissioned by this project. See the linked catalog records for rights information.

## Recreate
Install Pillow and the DejaVu fonts on Linux. Extract the repository's `Vicksburg 0.1 source.zip` and run `python build.py path/to/extracted-source`. The command checks each slug by finding the exact native unit key in that source, then writes all ten PNGs, the proof JPEG, and the identity manifest.

Formation identity references: Vicksburg National Military Park’s [Confederate order of battle](https://www.nps.gov/vick/learn/historyculture/order-of-battle-confederate.htm) and [Union order of battle](https://www.nps.gov/vick/learn/historyculture/order-of-battle-union.htm). Green’s title reflects the Arkansas and Missouri regiments in his mixed brigade.
