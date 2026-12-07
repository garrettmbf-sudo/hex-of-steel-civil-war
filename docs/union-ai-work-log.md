# Vicksburg Union AI work log

## 2026-12-07 — Scope and reconnaissance

**User direction:** focus only on building the Union AI; the human will play Confederate forces. Preserve the long Vicksburg experience. The user selected an adaptive command layer over native AI and asked for this work to be recorded in the repository.

**Completed:**

- Identified the exact 0.8 baseline at `3594bfced4a062f42b1c4b5b43b9da30e2695a25` and read its release notes and Vicksburg source through the authenticated GitHub connector.
- Identified the supplied Workshop packages: American Civil War, CivilWarMaps_JColeman, CivilWarUnits, and HarmonyCore 1.0.1. The last contains `0Harmony.dll` and `HarmonyCore.dll`.
- Confirmed that the installed game's log records HarmonyCore and the existing Vicksburg command, fire, supply, reinforcement, and siege hooks registering. The observed chat-disable exceptions belong to `MultiplayerChat.OnDisable`; no causal attribution to the proposed AI module is possible because that module does not exist yet.
- Compared the official SDK and installed game's AI method/field inventories; no differences were reported.
- Verified that the SDK and installed `Assembly-CSharp.dll` are byte-identical by SHA-256: `12039f1850caa6fcf7b139e87d55ffe3f7b09b807a881eb299854c5a8f6e87b9`.
- Inspected the native movement flow: `AI.Move` calls `GetTurnMovementGoal`, stores the returned goal, and calls native pathfinding. Identified attack-risk, activation-order, and defensive-position hooks.
- Verified the attack score contract from the local method body and its `CheckForAttack` call site: `GetAttackRiskRewardRatio` returns a signed benefit/risk score; the caller rejects negative scores and prefers a larger score. It is not a probability. Preserve the native negative rejection when adding Union caution or opportunity scoring.
- Wrote a concrete design for a separate Union-only Harmony module, including observation limits, persistent planning state, operational priorities, tactical coordination, fallback, and acceptance checks.

**Current status:** design review; no Union AI product code or compiled AI library has been produced or installed. Existing maps, graphics, clocks, and game files have not been changed.

**Design review:** a separate builder review found no important unanswered questions. The implementation choices explicitly assigned to the builder remain provisional until tested.

**Repository placement:** Vicksburg lives on `vicksburg-native`, whose head is the user's pinned 0.8 commit. Development documentation belongs on `codex/vicksburg-union-ai`, based on that commit; `main` is the separate Chickamauga line.

**Next:** review and approve the design; implement and test the pure decision model, the scoped native adapter, and save/reload continuity; then build a test package and run observable in-game acceptance checks.

**Limit:** the direct binary download of the private 0.8 archive was unavailable through an unauthenticated URL, and the connector could not return the large binary. The release notes and C# source were accessible. AI development can use the existing local base and compatible SDK without modifying that visual update.

See [the design](superpowers/specs/2026-12-07-vicksburg-union-ai-design.md).

