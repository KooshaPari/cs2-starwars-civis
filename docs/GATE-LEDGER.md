# Gate ledger (P0.6 skeleton + P0.12 seam)

Fail-closed harness: `scripts/check.sh` (bash on mac). G8 is evaluated **per
claimed behaviour**, never globally. A P4 gate row is deliberately **deferred
until P4 kickoff** and must not be retroactively applied to MVP acceptance.

| Gate | Status in this repo | Owner lane |
|---|---|---|
| G1 Manifest/schema | see `scripts/check.sh` (P0.4 wiring by P0.3 lane) | P0.4 |
| G2 Asset evidence | see `scripts/check.sh` (P0.3 wiring) | P0.3 |
| G3 Core tests | IMPLEMENTED (net8.0) | P0.2 |
| G4 Invariants | IMPLEMENTED via Headless.Tests | P0.2 |
| G5 Save/load | IMPLEMENTED via Headless.Tests | P0.2 |
| G6 Launch safety | Scanner `tools/scan_for_direct_launch.py`: zero direct-launch pairs in `.ps1/.py/.cmd/.bat/.sh`; defect injection proven. check.sh wiring via seams snippet (P0.3 lane merge) | P0.5 |
| G7 No-space (land mode) | Scanner `tools/no_space_lint.py --mode land`: explicit ban-path/config list, PASS; `G7(mode=space)` NOT_RUN (reserved undefined until G12); global portal/teleport/custody-shortcut ban; defect injection proven. check.sh wiring via seams snippet | P0.5/P0.8 |
| DI Defect injection | Two independent injections proven for G6 and G7 (planted token/pair caught, removed, rescan clean, repo untouched) | P0.5/P0.6 |
| G8 Live evidence | NOT_APPLICABLE on mac; desk-win `cs2ctl` only; **per claimed behaviour**, not global | later |
| G9 P0 reservation seams | G9a reserved ordinal unused/un-emitted; G9b phase-scoped lint + explicit ban list + defect injection; G9c empty `space.v1` namespace roundtrip (runtime core assertion NOT_RUN until core save code in repo); G9d ADR 0001 signed; G9e ADR 0002 + lint clean; G9f this ledger. check.sh wiring via seams snippet | P0.7-P0.12 |
| G10 ML/W&R add-on | NOT_RUN (reserved until P3 green) | P3.5 |
| G11 Niche/overlay add-on | NOT_RUN (reserved until P3 green) | P3.5 |
| G12 P4 entry gate | NOT_RUN and **no gate row for P4 added now**; deferred to P4 kickoff with signed guardrail amendment and P4 ADR | P4 |
| P4 gate row | DEFERRED: not created until P4 kickoff (G12 pass) | P4 |
| P2 load | PASS: MOD_LOAD_PROVEN 2026-12-15T09:18:49Z via interactive-session cs2ctl launch, fresh OnLoad exit after marker, Modding.log confirmation, clean teardown. Host bridge only, not any P2 feature. See `docs/P2-LIVE-STATUS.md` | P2 |
| P2.0 API surface | PARTIAL / NOT PASSED: broader metadata-only scan (23 assemblies, 13,018 types) found ZonePrefab/ZoneSystem types but no zone-registration, airport/sortie, network-system, or prefab-initializer endpoint. See `docs/P2-API-JUDGMENT.md` + `docs/P2-API-EVIDENCE-v3.txt` + method-level v4 evidence `docs/P2-API-EVIDENCE-v4-methods.txt` and fail-closed `docs/P2-API-EVIDENCE-v4-JUDGMENT.md` (no gate change) | P2 |
| P2 method-level inventory (v4) | PARTIAL / NOT PASSED: genuinely new method-level metadata scan across all 23 `Colossal.*`/`Game.*` assemblies (1876 type hits, 859 method hits). 4/18 needles FOUND (Airport test-only, ZonePrefab, ZoneSystem, AddPrefab); 14 NOT_FOUND. No zone-registration/spawn, airport/sortie, network/pathfind, or service-binding endpoint established; no call-site viability. See `docs/P2-API-EVIDENCE-v4-methods.txt` + `docs/P2-API-EVIDENCE-v4-JUDGMENT.md`. No gate change | P2 |
| P2.1-P2.5 features | BLOCKED: hard P2.0 prerequisite unmet; no authoritative endpoints, no headless feature tests, no live feature evidence. NOT started | P2 |
| P2 alternate evidence revisit | No new endpoint evidence found; P2 gates unchanged (P2.0 PARTIAL, P2.3/P2.5 BLOCKED). See `docs/P2-ALTERNATE-EVIDENCE-REVISIT.md` | P2 |
| P3.1 adapter (headless) | PASS: 89 contract checks in tests/P31.Tests; live coexistence gate BLOCKED/NOT_RUN (no behavior-bearing net48 build; see `docs/P3.1-LIVE-GATE-ATTEMPT.md` and `docs/P3.1-LIVE-BEHAVIOR-FEASIBILITY.md`) | P3.1 |
| P3.2 logistics adapter layer | PASS: 30 deterministic checks in tests/P32.Layer.Tests; repo-owned LogisticsAdapter over pinned core, no live evidence | P3.2 |
| P3.3 missions/IADS adapter layer | PASS: 42 deterministic checks in tests/P33.Layer.Tests; repo-owned MissionAdapter over pinned core, no live evidence | P3.3 |
| P3 cross-layer integration | PASS: 18 deterministic checks in tests/P3.Integration.Tests; all three adapters in one world via pinned core, naming profile presentation-only, no live evidence | P3.1-P3.3 |

No gate is marked PASS without a checker that actually ran. A feature with only
headless gates is reported as "headless-verified only", never "working in game".
No seam changes gameplay state, core save format or invariants (P0.7-P0.12).
