# Chickamauga counter readability pass

User request: keep the illustrated counters, enlarge names and unit types, improve faction color and sprite contrast, and make named portraits consistent in color and framing.

Use the existing procedural counter renderer and historical color cutouts already supplied by the user. Keep the same PNG canvas, occupied bounds, native asset keys, CSV statistics, maps and gameplay modules. Full color portraits replace the renderer's four special sepia/source exceptions. Use a larger two-line identity area and short, explicit branch headings.

Tasks:
- [ ] Audit the 111 native rows and map them to the placement roster; distinguish the two Kings and two Beattys, expand Van Cleve, and identify Colquitt commanding Gist's brigade. Label representative/generic pieces honestly.
- [ ] Render all 111 counters using original transparent sprites, stronger faction palettes, contrast backdrops, uniform portrait medallions and larger names. Generate actual-size before/after proofs.
- [ ] Inspect the shipped UnitGO API and constrain any facing correction to the exact ANA artwork and two Chickamauga scenarios. Build against the installed game if a safe hook is available; keep untested code out of the installed profile.
- [ ] Verify native key coverage, PNG geometry, font fit, portrait provenance, package hashes, and unchanged gameplay data. Publish the source and additive package on a separate codex branch in the existing repository.

Review focus: long battery names must wrap; duplicate surnames must remain distinguishable; generic counters must not acquire invented identities; gray uniforms need separation from their backdrop; no global sprite-facing changes or save edits.

Historical references: U.S. Army Staff Ride Handbook for the Battle of Chickamauga, appendices A/B and Gist/Colquitt discussion; original placement roster. Counter names are display text; engine lookup keys remain byte-identical for existing saves and command-rule matching.
