# P2.0 API evidence judgment (recorded 2026-12-15)

This records the final P2.0 standing so the repo is honest about what the load proof does and does not mean. Raw sources:

- `docs/P2-API-EVIDENCE-v3.txt` - verbatim metadata-only multi-assembly dump (23 assemblies, 13,018 types, SHA-256 `55a9a2bbea9357130e70c814dac07d492554e729f5a40449c5664b3ae5339e0c`). Scan run on [desk-win] via `System.Reflection.Metadata`/`PEReader`: type tables and signature blobs only, no IL bodies, no game launch, no `.cok`.
- v2 evidence (external scratch, `~/CodeProjects/temp/swmod-p2/P2-API-EVIDENCE-v2.md`) adds method-level public members for `Game.Net`, `Game.Pathfind`, `Game.Prefabs.PrefabSystem`, `Game.Zones.ZoneUtils`, and `Game.Vehicles.Aircraft`.

## P2.0 verdict: PARTIAL, gate NOT passed

The gate requires an exact public surface for network/pathfind, zone registration, airport/aircraft endpoints and prefab service binding. The scan found:

- **Zone:** `Game.Prefabs.ZonePrefab`, `ZoneSystem`, `ZonePrefabs`, `ZonePrefabInitializeSystem` exist as public types with public helpers (`SetZoneAlpha`, `GetPrefab`, `GetPrefabs`, `AddPrefabsReader`, `GetZoneCategory`). No `RegisterZone`, `ZoneRegistration`, or zone registration/spawn endpoint was found in any of the 23 assemblies scanned. Type existence is not registration API evidence.
- **Network/pathfind:** `Game.Net.Edge`/`Node`/`EdgeLane`, `Game.Pathfind.PathNode`/`NativePathfindData`/`ModificationJobs` and their public members exist (v2). No public `NetworkSystem`, `PathfindSystem`, or `TransportNetwork` type was found, and how the game hands out `NativePathfindData` is unverified.
- **Airport:** no `Airport`, `AirportSystem`, `AirportBuilding`, `Airbase`, `Flight` or `Sortie` type in any scanned assembly. The only `Airport` substring hit is a private compiler-generated test state-machine `<TestInternationalAirport01>d__24` in `Game.TestScenarios.dll`, not an API. v2 found public `Game.Vehicles.Aircraft`/`Airplane`/`Helicopter` component types, but no airport service or sortie endpoint.
- **Prefab binding:** `PrefabSystem.AddPrefab`/`AddOrUpdatePrefab` methods exist (v2, method level). v3's `AddPrefab` NOT_FOUND row refers to a *type* name only and does not contradict this. No `EntityPrefab`, `IPrefabInitializer`, or `ServiceBinding` type was found.

Airport, zone registration, and prefab initializer endpoints remain UNVERIFIED. Per `PLAN-v2.md` §4, P2.0 is a hard fail-closed prerequisite, so no P2.1-P2.5 task may be marked started.

## Consequences

- P2 load gate: PASS (`MOD_LOAD_PROVEN`, 2026-12-15T09:18:49Z, see `docs/P2-LIVE-STATUS.md`). The net48 IMod bridge builds, deploys, and loads in game. That proves the host bridge, not any P2 feature.
- P2.0 API gate: PARTIAL / NOT PASSED (this note).
- P2.1 (functional skylane networks), P2.2 (airport behavior), P2.3 (hyperspace VFX), P2.4 (true new zones), P2.5 (structural-safety pass): **BLOCKED**. No authoritative public endpoints, no headless feature tests, no live `cs2ctl` feature evidence. Not in progress.
- P2 is therefore closed as **load-proof complete, API-gated features not started**. This verdict must not be read as feature completion.

No decompilation, no IL bodies, no `.cok` reads, no direct `Cities2.exe` launch were used to reach this verdict.
