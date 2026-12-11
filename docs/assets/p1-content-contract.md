# P1 content contract (asset-only tier)

Status: **contract only, no shipped P1 assets exist**. This document defines the
stable identifiers, tags and fidelity rules for P1.1-P1.7 content rows. It does
**not** authorize any asset ingest. Every rule here is fail-closed: a missing or
contradictory field fails the gate rather than being inferred.

Scope references: `PLAN.md` §4 P1, `PLAN-v2.md` §4 P1 + §5,
`temp/swmod-p0/P1-RECON.md`. No `.cok`/`.cid` binary, decompiled source,
downloaded byte, game launch or `.cid` binary is part of this contract.

## 1. Stable Prefab ID format

A Prefab ID is an opaque, immutable string used only to *reference* content, so
removing an optional fan-content layer leaves the mod loadable.

- Pattern: `^[a-z][a-z0-9_]*(\.[a-z0-9_]+){1,3}$` (same grammar as
  `docs/civis-mvp/schemas/prefabs.schema.json`).
- Lowercase ASCII only; 2 to 4 dot-separated segments; no franchise names in
  the *core* contract layer. Themed names, if any, live only in the optional
  fan-content layer.
- IDs are never derived from a local file path, workshop ID or hash. They are
  declared once and then frozen.
- Example of *shape* only (not a real asset): `civis.prefab.example_civic_a`.

## 2. Vanilla fallback rule

Every non-render-only entry **must** declare `vanillaFallbackPrefabId`, a stable
Prefab ID naming an existing vanilla CS2 prefab that provides the same base
service/vehicle/vessel/zone behaviour.

- Removing the fan-content pack must not break placement, traffic, service or
  zoning: the mod resolves to the vanilla fallback.
- Fallback is required even when a real themed asset is later ingested. A row
  without a fallback is rejected by the headless contract test.
- The fallback is a declaration, not a claim that the vanilla asset was
  inspected on this host. Live verification is a separate desk-win gate
  (`cs2ctl`), never asserted from headless checks.

## 3. Service-tag contract

Each non-render-only entry carries at least one `serviceTag` drawn from this
closed vocabulary. Tags bind the row to its P1 task; an unknown tag fails closed.

| Tag | P1 task | Meaning |
|---|---|---|
| `civic` | P1.1 | Themed civic/government building |
| `police` | P1.1 | Themed police/emergency service building |
| `service` | P1.1 | Generic service building |
| `vehicle` | P1.2 | Ground vehicle reskin (vanilla vehicle category, no new spawn code) |
| `vessel` | P1.3 | Ship/vessel reskin (vanilla vessel class + dock rules) |
| `airport` | P1.5 | Airport visual pad/hangar variant |
| `district` | P1.6 | Themed restyle of an existing zone type (no new zone registration) |
| `skylane-prop` | P1.4 | Decorative skylane/near-orbit prop; **must** also be `renderOnly` |

Rules:

- `serviceTags` is a non-empty array of unique tags from the table above.
- A `skylane-prop` entry is render-only by definition; it must not carry a sim
  endpoint claim (see §5).
- Service tags describe *authored intent*. They are not evidence that a service
  is simulated. Only the P2/P3 phases may add behaviour, and only after the P2.0
  authoritative API gate passes.

## 4. Fidelity classes

| Class | Name | Allowed content |
|---|---|---|
| `A` | asset-only | Prefab ID + vanilla fallback + service tags + license evidence + LOD/hash metadata. No declarative wiring to other manifests. |
| `A+` | declarative wiring | Everything in `A`, plus optional `prefabId`/`blueprintRef`/`fanPack` references into the existing declarative manifests. Still **no C# systems, no sim endpoints**. |

- Both classes are content/data only. Neither claims runtime behaviour.
- `fidelityClass` is required on every entry and is one of `A`, `A+`.
- An `A+` entry that references another prefab must use a valid stable Prefab ID;
  dangling references fail the headless gate.

## 5. RENDER_ONLY marker rule

`renderOnly: true` is mandatory for every decorative skylane, near-orbit horizon
and hyperspace-themed visual (P1.4). It means: **visual mesh/spline/light trail
only; never a simulated network, route, spawn or transport endpoint**.

- A render-only entry must set `renderOnly: true` and carry a `liveGateNote`
  naming the deferred desk-win visual/frame-time gate. It still needs a stable
  ID, `sourceClass`, `licenseEvidenceKey`, `hash`, `lodTier` and
  `fidelityClass`; it is **exempt from `serviceTags` and `vanillaFallbackPrefabId`**
  because it has no sim behaviour to fall back to.
- A render-only entry must not contain any forbidden sim token. Forbidden tokens
  are runtime-simulation claims such as a space-domain constant, a galactic HUD
  or map, orbital bombardment, a hyperspace engine type, off-map coordinates or
  a portal/teleport/custody-shortcut claim. The headless test holds the exact
  token list and assembles it at runtime so the linter cannot self-trigger.
- Relabeling a render-only prop as a simulated space lane is a contract breach
  and fails §1.1 of the plan (land-mode invariance).
- The release notes must state plainly that skylanes and hyperspace are
  decorative in P1.

## 6. Required fields (P1.1-P1.7)

Every entry supplies: `prefabId`, `sourceClass` (`vanilla` or `cc0`/`cc-by`
fan-content class), `vanillaFallbackPrefabId` (non-render-only only),
`serviceTags` (non-render-only only), `licenseEvidenceKey`, `hash` (sha256),
`renderOnly`, `lodTier` (`lod0`|`lod1`|`lod2`), `fidelityClass`, and
`liveGateNote`. The schema `docs/civis-mvp/schemas/p1-asset-example.schema.json`
and synthetic fixture `manifests/p1_assets.example.json` exercise all of these.

## 7. License evidence and synthetic examples

- **Every shipped asset must have a row in `assets/LICENSE-EVIDENCE.md` before
  release.** `licenseEvidenceKey` references that row's anchor. A missing,
  empty or contradictory row fails G2 (`scripts/check_license_evidence.py`).
- Accepted sources are CC0 (preferred) or CC-BY with exact author, verbatim
  license and a "changes made" note. Rips, converted PDX assets, logos, named
  characters/ships and label-only license claims are rejected.
- **Synthetic examples never ship.** `manifests/p1_assets.example.json` is a
  fixture with fake IDs, a made-up sha256 and a `syntheticExample: true` marker.
  It is not ingested as shipping content by `scripts/check.sh`, is not
  referenced by any shipping manifest, and must never be given a real
  LICENSE-EVIDENCE row. `check.sh` runs the standalone fixture validation
  as required gate P1C (commit `e20d1be`); the gate validates the fixture only
  and ships no P1 rows. The separate P1M gate validates the shipping manifest
  `manifests/p1_assets.json` with the same contract rules. Any attempt to
  treat it as a shipped asset fails the headless exclusion test and the evidence
  gate.
- Real asset rows stay blocked until desk-win `cs2ctl` evidence is captured
  by a separate, authorized lane. The shipping manifest `manifests/p1_assets.json`
  is validated by the committed P1M gate (`scripts/check.sh`, via
  `python3 tests/test_p1_contracts.py --real`), which applies the §1-§6 rules to
  real rows and fails closed on any defect. P1M validates manifest contract
  shape and local consistency only: it does not ingest binary bytes, verify
  hashes against on-disk files, or claim any live desk-win evidence. P1C remains
  scoped to the synthetic fixture; G2 remains the license-ledger checker.
