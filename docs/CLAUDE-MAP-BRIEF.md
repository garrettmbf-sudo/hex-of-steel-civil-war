# Instructions for the next Hex of Steel Civil War mapping pass

Read `docs/HEX-OF-STEEL-CIVIL-WAR-MAPPING.md` before changing this map. Use the actual target game's behavior and registered native coordinates. This is especially important for Atlanta's separate operational and tactical pipelines.

1. Identify the exact scenario, source window, game version, mod load order, scale and coordinate transform. Hash the baseline. Export its native terrain/objectives with the supplied inert audit tool.
2. Build one feature register for terrain, waterways, roads, rails, crossings, settlements and objective names. Generate native terrain and art/labels from that register.
3. Represent ordinary passable creeks as appropriate **land terrain with a persistent, tested movement-cost increment**. Do not turn every blue line into native River. Preserve woodland/ridge context. Decide and test road/ford behavior explicitly.
4. Do not rely on a serialized +1 MP edit bound to an unchanged terrain name: native template refresh can overwrite it. Use registered named profiles or a verified scoped, idempotent runtime implementation; test next-turn and save/reload behavior.
5. Give important objectives explicit sourced names. Keep geographic labels, town footprints and VPs separate. Export `CityName`/VP flags from the actual built `.sav` and compare with the map and Objectives panel. Review blanks, generic values, duplicates and nearest-place guesses.
6. Confirm the native rail/bridge state. Painted rail does not create Railroad; a painted deck does not create a crossing. Use shared sockets, real approach directions and matching intact/destroyed/rail-cut art.
7. Prove geometry with even/odd columns and distributed control points before decorating. Reject missing source coverage and source/native orientation mismatches.
8. First deliver a small specimen with creek, road, river, bridge, railway and named objective. Move actual roster units across it, let AI use it, save/reload, and inspect actual in-game screenshots at normal/close zoom.
9. Only then rebuild the full map. Preserve deterministic seeds and build inputs. Use source proofs for art review and native/live tests for rules acceptance.
10. Report source changes, native read-back, movement/AI/supply observations, unresolved cases, hashes and rollback instructions separately. Do not call a map playable or historically accurate because its preview looks convincing.

Return the feature register, terrain/profile changes, objective-name report, crossing/route audit, source and in-game proofs, and an honest acceptance checklist. Start with the broken specimen rather than another full-map art redesign.
