# 0.7.5 — Spring Hill, the South Approach

Map-art overlay for Hood Strikes North 0.7.4. It adds hand-engraved style hachures on the existing high ground, varied November tree silhouettes in the existing woods, and light furrows on the open ground near the pike. The furrows are illustrative, not claims about historical field boundaries. No movement, line-of-sight, or cover values were edited.

The art is drawn once onto the native 144 px tile registration grid, then sliced into 108 existing tile names. The build asserts that all original alpha, transport strokes, and marked objective/supply/relay pixels are unchanged. Its update ZIP contains the manifest and Spring Hill graphics only. It leaves the current Field Orders panel, counters, save files and Columbia intact.

To reproduce from a staged 0.7.3/0.7.4 build, use Pillow and NumPy, set HSN_073_BASE to the staged mod directory and HSN_SPRING_INPUT to the matching generated spring-hill pilot.json. Run paint_pike.py and then preview_pike.py. The side-by-side rendering uses the actual tile files but is not a Steam screenshot.
