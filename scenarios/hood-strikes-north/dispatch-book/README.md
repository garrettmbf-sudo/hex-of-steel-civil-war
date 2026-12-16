# Hood Strikes North 0.7.4 — Dispatch Book

The Field Orders panel now uses a ruled parchment ledger and a slim brass-framed header. Available orders, refusals, reports, and the native replacement quote have distinct areas. Decorative elements do not intercept mouse input. The desk remains collapsed at scenario start; the Union Spring Hill wagon row is still shown only on its eligible side and board.

Apply over 0.7.3: the release replaces only the manifest and Field Orders DLL. The four native saves, terrain, counters, battle lines, supply, and replacement rules do not change.

To rebuild, put the Orders source changes over the 0.7.3 Field Orders source, build against the same Hex of Steel 8.5.2 SDK, and run verify_art.py beside the previous staging directory. The verifier compares all non-UI rule source byte-for-byte and checks contrast, bounds, and the ZIP. preview.py is an optional offline style rendering using the shipped Spring Hill tiles and the same palette and row layout. It is not a Steam screenshot. Steam rendering and interaction have not been verified.
