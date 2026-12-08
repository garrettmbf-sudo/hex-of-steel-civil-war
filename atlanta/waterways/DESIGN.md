# Atlanta waterways repair

User requirements: full 0.6.18, approved flags, continuous one-hex-wide river artwork, native purchased pontoons usable away from permanent bridges, and coherent Resaca roads. Union access is stronger; Confederate access is scarce.

The map has 248 River cells and ten Bridge cells. Its atlas paints narrow river lines instead of operational water footprints. Preserve terrain unless a verified gap breaks the barrier. Hex-wide channels are gameplay abstraction at 2,000 yards per hex, not literal historical width.

Stock 8.5.2 supports `IsPontoonBridge=true` and `BuiltByEngineers=true` unit deployment. Add one purchasable profile per country. Restore stock engineers' `IsAmphibious=true` and `IsPontoonBridge=true`, omitted from Atlanta's original definitions. Let the native reserve panel enforce adjacency, action, enemy, occupation and river checks. The mod's repair AI stays separate from player pontoon deployment.

Use finite manpower and monetary costs for procurement scarcity, clearly labeled as balance assumptions. Do not predeploy pontoons or restrict them to named ferry sites. Pontoons must not restore cut railroad connectivity.

Rebuild water artwork from native water cells. Smooth road paths through shared boundary sockets from the real road graph. Rebuild affected bridge plates with intact, destroyed and rail-cut variants. Preserve north-up, country/unit IDs, dimensions, authored rails, supply and arrivals. Back up saves; never rewrite them.

Acceptance: purchase and deploy beside an eligible engineer on an unbridged river; move friendly infantry across; reject hostile, occupied and unprepared sites; destroy/remove the pontoon and close passage. Independently test permanent bridge repair/demolition and railway closure. Inspect Resaca at normal/close zoom and after save/reload.
