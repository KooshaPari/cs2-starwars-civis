# Operator decisions resolved this turn (2026-12-10/11)

These override the v2 plan defaults where stated. Recorded here as the repository ledger;
the v2 planning document remains the rationale source (`~/CodeProjects/temp/swmod-plan/PLAN-v2.md` §8).

| Decision | Resolution | Notes |
|---|---|---|
| D1 | **C, post-MVP P4** | Full space with galactic map is desired end-state but extraneous/post-MVP. D1-P4 (guardrail amendment + authority ADR) is explicitly deferred; no P0-P3 gameplay effect. |
| D3 | **B, themed naming everywhere including clean core, IP risk accepted by operator** | Implemented behind a single manifest switch: `mod/mod.json:namingProfile` selects `starwars` or `generic` from `docs/naming/*.profile.json`. The switch exists so themed vocabulary can be flipped to generic without a rewrite. No logos, insignia or ripped assets; profiles are labels and `world.Events` strings only in P0-P3. Core source is never copied or modified. |
| D8 | **A, bounded ML/W&R slice** | After P3 green: one freight loop, 3-5 recipe bindings, one housing class, one commute cohort, one guest-worker flow, causal UI. `p1r` stays golden oracle. Lifelines/repair and planner extension are stretch. |
| D9 | **A, WCON + authority + trait side tables + component UI, lineage stretch** | Operator said "best of A/B for 3"; I chose A. P3.5 add-on: WCON + direct-control authority tiers + WorldBox skill/weaponry/mind side-table overlays keyed by `PolityId`/`UnitId`, plus component-hit UI. `LineageData`/DNA and cover/LOS overlay are stretch. No per-soldier inventories, looting or first-person aiming. |
| D10 | **A, metadata-only mod scrape, no ingest** | Authorize metadata-only scrape of PDox mods via authenticated/browser route when available. No ingest, no install, no code copy; `[verify]` evidence only, never a P3.5 blocker. G10g enforces zero ingested bytes. P4 kickoff remains separate. |

Unresolved/deferred by design: D1-P4 (P4 kickoff), D2/D4-D7 retain v2 defaults until separately
revisited. No decision here authorizes launching `Cities2.exe` directly or committing game binaries.

## Verification notes (2026-12-11)

- net8.0: `dotnet build` + `dotnet test` green (19 checks; pinned core commit above).
  This mac has only the .NET 9 runtime, so `tests/Headless.Tests/Directory.Build.targets`
  runs the net8.0 console test assembly with `DOTNET_ROLL_FORWARD=Major` and bypasses
  VSTest's missing net8.0 host/Newtonsoft.Json dependency. The assembly target stays net8.0.
- net48 core reference: `dotnet build ... -f net48 -p:CivisCoreTfm=net48` succeeded
  with `-p:GenerateAssemblyInfo=false -p:GenerateTargetFrameworkAttribute=false`
  in an isolated intermediate directory (the upstream project's persisted obj had
  duplicate generated attributes). This proves the **core** net48 target compiles.
  The game-facing bridge net48 build is **NOT_RUN**: CS2 game DLLs
  (`Cities2_Data/Managed/Game.dll`, Unity/Colossal assemblies) are absent on mac.
  No fake bridge build is claimed.
