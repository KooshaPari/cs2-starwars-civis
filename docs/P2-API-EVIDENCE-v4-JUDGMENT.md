# P2.0 fail-closed judgment: v4 method-level metadata inventory

Date: 2026-12-19. Lane: genuinely new method-level metadata scan over all 23
managed `Colossal.*`/`Game.*` assemblies on desk-win. This judgment is
deliberately fail-closed: metadata existence is never treated as a usable
registration, spawn, binding, or gameplay endpoint.

## What v4 is, and why it is genuinely new
- v2 (`docs/P2-API-EVIDENCE-v2.md` in `~/CodeProjects/temp/swmod-p2`):
  method-level, but `Game.dll` only.
- v3 (`docs/P2-API-EVIDENCE-v3.txt`): type-name-level across 23 assemblies.
- v4 (`docs/P2-API-EVIDENCE-v4-methods.txt`): **method-level** across the
  **same 23 assemblies**. Each hit carries assembly + declaring type + method
  name + visibility (`attrs=`) + decoded ECMA-335 signature + `rawSig=` hex of
  the signature BLOB. `SIG_ERROR` entries are authoritative via `rawSig=`.
- Source managed path: `C:\Program Files (x86)\Steam\steamapps\common\Cities Skylines II\Cities2_Data\Managed`.
- Scanner: `~/CodeProjects/temp/swmod-p2/Program.v4.cs`,
  sha256 `dda2f3116951e6494fac7390e2ae0fb5d272ef8671405d28ee7a1ef728bcd5f8`.
- Raw output: `~/CodeProjects/temp/swmod-p2/P2-API-EVIDENCE-v4-methods.raw.txt`,
  sha256 `92cd582159028fe54049fe506c28c06a88f6cabff7de50b3e95a68060ce52503`.
- Evidence file `docs/P2-API-EVIDENCE-v4-methods.txt`, final-line-excluded
  sha256 `db26d2ee4df6b266b592c5c3dd9e5dbb50e793b9e8e96aabc70aa647fc7da57d`
  (bytes up to but not including the final `EVIDENCE_FILE_SHA256=` line;
  verifiable with the python one-liner in the evidence header).
- Hard constraints honored: `METADATA_ONLY=true`, `IL_BODIES=false`,
  `GAME_CONTENT=false`, `DECOMPILE=false`, `GAME_LAUNCH=false`. `PEReader` +
  `MetadataReader` only; no method-body reads, no `.cok`, no decompile, no
  game launch. All `path:line` references below are physical lines into the
  corrected evidence file (48/48 FOUND refs verified to resolve to TYPE/METHOD
  lines; zero bad refs).

Counts: 23 assemblies scanned, 1876 type hits, 859 method hits, 1007 raw
output lines, 1021 evidence-file lines. 4 of 18 needles FOUND, 14 NOT_FOUND.

## Requirement-by-requirement judgment

### Zone registration
- `RegisterZone`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:963`).
- `ZoneRegistration`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:964`).
- `Game.Prefabs.ZonePrefab` TYPE exists (`docs/P2-API-EVIDENCE-v4-methods.txt:878`, `Game.dll`) and has methods
  including `ZonePrefab::InitializeBuilding` (`docs/P2-API-EVIDENCE-v4-methods.txt:880` area, public) and
  `Game.Prefabs.ZonePrefabInitializeSystem::OnCreate/OnUpdate` (near `docs/P2-API-EVIDENCE-v4-methods.txt:890`).
- `Game.Prefabs.ZoneSystem` TYPE exists (`docs/P2-API-EVIDENCE-v4-methods.txt:892`, `Game.dll`) with
  `ZoneSystem::InitializeZonePrefabs` at `docs/P2-API-EVIDENCE-v4-methods.txt:899` (`Private`, `instance void()`).
- `AddPrefab` method hits include `Game.Serialization.CheckPrefabReferencesSystem::AddPrefabReferencesUser`
  (`docs/P2-API-EVIDENCE-v4-methods.txt:148`) and `Game.Prefabs.PrefabSystem::AddPrefab` (`docs/P2-API-EVIDENCE-v4-methods.txt:492`, public,
  `bool(PrefabBase, string, PrefabBase, ComponentBase)`).
- **Judgment: FAIL-CLOSED.** These are type/method-existence facts only. No
  zone-registration or zone-spawn endpoint, no call-site viability, and no
  public registration sequence is established. `InitializeZonePrefabs` is
  `Private`. Type existence does not close zone registration.

### Airport / sortie
- `Airport`: FOUND only as `<TestInternationalAirport01>d__24`, a
  `NestedPrivate, Sealed` async state machine in `Game.TestScenarios.dll`
  (`docs/P2-API-EVIDENCE-v4-methods.txt:109`), with `MoveNext`/`SetStateMachine` methods (`docs/P2-API-EVIDENCE-v4-methods.txt:110-111`).
  This is test-scaffold metadata, not a gameplay airport endpoint.
- `AirportSystem`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:960`).
- `AirportBuilding`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:961`).
- `Airbase`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:962`).
- `Flight`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1017`).
- `Sortie`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1018`).
- **Judgment: FAIL-CLOSED.** No airport system, airport building, airbase,
  flight, or sortie endpoint. The only `Airport` hit is a private test state
  machine and cannot be used as evidence of an airport spawn/registration API.

### Network / pathfind
- `NetworkSystem`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1013`).
- `PathfindSystem`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1014`).
- `TransportNetwork`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1015`).
- `Skylane`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1016`).
- `Game.Pathfind.NativePathfindData` metadata was documented in v2
  (`docs/P2-API-EVIDENCE-v2.md:48`) with public `.ctor(Allocator)` and public
  mutation API, but no static accessor visible; who constructs/hands out the
  struct is `NOT_VERIFIED`, and call-site viability is `NOT_VERIFIED`.
- **Judgment: FAIL-CLOSED.** v4 adds no network/pathfind system endpoint; the
  v2 `NativePathfindData` acquisition question remains unverified.

### Prefab binding
- `AddPrefab` method FOUND: `Game.Prefabs.PrefabSystem::AddPrefab`
  (`docs/P2-API-EVIDENCE-v4-methods.txt:492`, public, signature above). Additional `AddPrefab*` hits at
  `docs/P2-API-EVIDENCE-v4-methods.txt:148`, `docs/P2-API-EVIDENCE-v4-methods.txt:704`, `docs/P2-API-EVIDENCE-v4-methods.txt:748`, `docs/P2-API-EVIDENCE-v4-methods.txt:908`, `docs/P2-API-EVIDENCE-v4-methods.txt:921`.
- `EntityPrefab`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1004`).
- `IPrefabInitializer`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1005`).
- `ServiceBinding`: NOT_FOUND (`docs/P2-API-EVIDENCE-v4-methods.txt:1006`).
- **Judgment: FAIL-CLOSED.** `PrefabSystem::AddPrefab` is a prefab-add method
  declaration, not a service-binding endpoint. No `EntityPrefab`,
  `IPrefabInitializer`, or `ServiceBinding` declaration exists in any of the
  23 assemblies, so no service-binding API is established.

## Verdict
**P2.0 remains PARTIAL / NOT PASSED. No gate reclassified.**
- P2.1-P2.5 remain BLOCKED / NOT_STARTED.
- P3.1 live behavior-bearing bridge remains NOT UNBLOCKED.
- v4 closes only the evidence-collection gap (method-level across 23
  assemblies). It does not close any P2.0 functional endpoint requirement.
- No game launch, no IL body reads, no `.cok`, no decompile in this lane.
  No commit, no push, no other repo file touched by this lane.
