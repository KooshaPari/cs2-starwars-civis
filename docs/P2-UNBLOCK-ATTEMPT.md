# P2.3/P2.5 authoritative API unblock attempt (2026-12-16)

Operator chose B then A: attempt to unblock P2.3 (hyperspace VFX) and P2.5 (structural-safety pass) with authoritative API evidence before starting P3.1. This records the B verdict. All fetches were read-only; no game launch, no decompile, no `.cok`, no repo feature code.

## Authoritative sources consulted

1. CS2 Modding Handbook (`BrokeAssSoftware/cs2-modding-guide`, branch `integration`, README updated 2026-07-04). Described as source-verified: every code claim cited to a real public mod at a pinned commit. Relevant pages fetched verbatim:
   - `explanation/ecs-fundamentals.md` (source_version 1.6.0f1, status source-verified; canonical pins realistic-path-finding@50645fa, traffic-tool-essentials@1097359, magic-mail@6fb3d2b, anarchy@a6311e8, advanced-road-naming@559e72c).
   - `reference/system-update-phases.md` (status source-verified; pins time2work@d42921f, advanced-road-naming@559e72c, write-everywhere@13c70eb, TTE@1097359, RPF@50645fa, better-bulldozer@4408466). Caveat: static-source check only, not run against live 1.6.0f1.
   - `reference/game-systems/pathfinding-transit.md` (status source-verified, last_reverified 2026-07-05; RPF@50645fa, road-speed-adjuster@e0c0c0b3). Caveat: static source reads, moving target across patches.
   - Each page links the official wiki (`https://cs2.paradoxwikis.com/Modding`) as the authoritative live type list and marks itself patch-sensitive.
2. Official wiki search results confirmed the wiki pages exist but direct fetch was not attempted here (the handbook explicitly delegates the authoritative live enum/type list to the wiki). Web evidence is **static source-verified at pinned commits**, not live-game verified.
3. Local WSII authoritative evidence (`~/.gemini/.../War-Skylines-II/docs/civis-mvp/`), updated 2026-12-16: `00_AGENT_BRIEF.md` §4 (CIVIC006/CIVIC520: no main-thread structural `EntityManager` mutations in `OnUpdate`; use `EntityCommandBuffer` via `EndSimulationEntityCommandBufferSystem`/`ModificationEndBarrier`; Burst switch `UNITY_BURST_DISABLE_COMPILATION=1`; PLVS rebinds `Entity` refs after load), `04_COMBINED_ARMS_ECS.md` (on-map tactical detail bubble, ECB consequence sink, PLVS rebind), `06_TEST_AND_VERIFICATION.md` (Roslyn safety analyzers, Tier-3 soak), `AIR_DEFERRED_SCOPE.md` (air core delivered Unity-free; game build verification explicitly NOT_RUN).

## What this establishes

- **P2.5 structural-safety *rules*: VERIFIED (source level).** ECB deferral, barrier producer handshake (`AddJobHandleForProducer` / `AddCommandBufferWriter`), no mid-iteration structural change, Burst switch, and PLVS rebind are all documented with pinned mod source. These match the plan's P2.5 requirements exactly.
- **P2.5 *completion*: NOT_PROVEN.** The rules say how to implement safely; they do not supply our game-facing endpoint inventory. No headless structural tests for our bridge exist, no static `EntityCommandBuffer`-only scan gate exists in this repo, and no live soak via `cs2ctl` has run. P2.5 depends on P2.1-P2.4, which remain BLOCKED.
- **P2.3 hyperspace VFX: NOT_UNBLOCKED.** The handbook gives the generic ECS/rendering phase hooks (`Rendering`, `PreCulling`, `GameSimulation`) and confirms effect/transform systems are possible in principle. It does NOT provide a verified "spawn hyperspace VFX" public endpoint, and the pathfinding page explicitly says aircraft/ship routing internals are out of scope. P2.3 also depends on §1.1 custody-preserving movement, which is not established by these docs. No live VFX evidence exists.
- **P2.0 gate: still PARTIAL.** The handbook is source-verified community research + official-wiki links, not the authoritative in-host public-surface pass the fail-closed gate demands for zone registration, airport endpoints, `NativePathfindData` acquisition and prefab service binding. Its own pages are marked patch-sensitive/static-source-only. We do not reclassify P2.0 as PASSED.

## Verdict

**B attempt complete: rules evidence gained, gates NOT unblocked.** P2.3 remains BLOCKED (no verified VFX endpoint or movement integration). P2.5 remains BLOCKED (rules verified, but depends on P2.1-P2.4 and has no tests/live soak). P2.0 remains PARTIAL. No feature code was written against these docs; per the fail-closed rule, P2.1-P2.5 stay NOT_STARTED.

Proceeding with A: P3.1 faction adapters (depends only on P0.2/P0.4, not on P2.x).
