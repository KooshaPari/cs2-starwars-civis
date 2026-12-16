# P2 alternate evidence revisit (2026-12-16)

Operator chose A+B+C. Lane C is an alternate P2 evidence revisit: look for any
authoritative endpoint evidence that could unblock P2.0/P2.3/P2.5 beyond what
the closed P2 record already contains. This records the verdict. All work was
read-only over evidence already in the repo; no game launch, no decompile, no
`.cok` access, no new external source acquisition, no feature code.

## What was revisited

- `docs/P2-API-EVIDENCE-v3.txt` (154 lines, SHA-256
  `55a9a2bbea9357130e70c814dac07d492554e729f5a40449c5664b3ae5339e0c`),
  the authoritative metadata-only multi-assembly dump (23 assemblies, 13,018
  types). Hash matches the value recorded in `docs/P2-API-JUDGMENT.md`, so the
  evidence file has not drifted.
- Needle audit re-read directly from the dump (lines 136-153): every hard
  prerequisite needle from P2.0 is either `NOT_FOUND_anywhere_scanned` or is a
  non-API false positive.
  - Airport family: `AirportSystem`, `AirportBuilding`, `Airbase`, `Flight`,
    `Sortie` all NOT_FOUND. The only `Airport` hit is
    `Game.TestScenarios.dll:<TestInternationalAirport01>d__24`, a private
    compiler-generated test state machine, not a public endpoint.
  - Zone registration: `RegisterZone`, `ZoneRegistration` NOT_FOUND. Only the
    `ZonePrefab`/`ZoneSystem` type family is present, which is type existence,
    not a registration/spawn endpoint.
  - Prefab binding: `EntityPrefab`, `IPrefabInitializer`, `ServiceBinding`,
    `AddPrefab` (type-name needle) all NOT_FOUND in the v3 dump. The separate
    v2 record of `PrefabSystem.AddPrefab`/`AddOrUpdatePrefab` methods is a
    method-level observation and does not supply an initializer or service
    binding endpoint.
  - Network/pathfind: `NetworkSystem`, `PathfindSystem`, `TransportNetwork`,
    `Skylane` NOT_FOUND. `NativePathfindData` type existence is not proof of
    how the game acquires or populates it.
- `docs/P2-API-JUDGMENT.md`, `docs/P2-LIVE-STATUS.md`, and
  `docs/P2-UNBLOCK-ATTEMPT.md` were re-read for consistency. No contradictory
  or previously overlooked claim was found.
- The stalled C worker produced no report file and no new evidence artifact;
  nothing from that lane is relied on here.

## Verdict

**No new authoritative endpoint evidence found. P2 gates unchanged.**

- P2 load: PASS (`MOD_LOAD_PROVEN`, host bridge only). Unchanged.
- P2.0 API surface: PARTIAL / NOT PASSED. The hard prerequisites (zone
  registration, airport/sortie, network/pathfind acquisition, prefab
  initializer/service binding) remain unverified.
- P2.1-P2.5 features: BLOCKED / NOT_STARTED. In particular P2.3 (hyperspace
  VFX) still has no verified VFX endpoint or custody-preserving movement
  integration, and P2.5 still depends on P2.1-P2.4 plus structural tests/a live
  soak that do not exist.

No gate is reclassified, no feature is marked started, and no live evidence is
claimed. Per the fail-closed rule, P2 remains closed as load-proof complete
with API-gated features not started. This revisit does not authorize any P2
feature code.
