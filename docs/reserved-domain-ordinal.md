# Reserved domain ordinal (contracts only, P0-P3)

Status: ACCEPTED reservation seam (P0.7; signed 2026-12-11). Verification is
owned by the G9 assertion snippet in `~/CodeProjects/temp/swmod-p0/seams-check-snippet.sh`
(check.sh merge owned by the P0.3 lane), not by this document being scanned.

## Contract

The warfare-state domain contract currently admits the physical domains
`Land`, `Naval` and `Air` (values 0, 1, 2 in the pinned core). We reserve the
next ordinal, **3**, for a future `Space` domain. It is a documentation
reservation only:

- No `Domain.Space` enum member, field, property, command type, handler,
  validator branch, save key or serialization tag is added in P0-P3.5.
- `InferDomain` is unchanged: it continues to infer only land/naval/air from
  physical on-map entities. It never returns ordinal 3.
- Validation in P0-P3 rejects any use of ordinal 3 (or a `Space` label) in a
  command, manifest, save payload or test: `G9a` fails closed.
- No data is emitted with ordinal 3. Core save format sentinel stays `1`.
- At P4, the entry gate (G12) and the signed P4 authority ADR decide whether
  ordinal 3 becomes a real domain. Renumbering or inference changes are
  therefore not needed.

## Verification

`tools/no_space_lint.py --mode land` rejects `CIVIS_DOMAIN_SPACE_*` tokens in
explicit land paths; G9 assertions check this document's presence, that no core
save diff exists, and that the ordinal is not emitted. `tests/test_space_namespace.py`
checks the namespace seam described in `docs/save-namespace.md` and marks any
runtime core assertion NOT_RUN until core save code is available in this repo.

Evidence source: space-tier audit §3; PLAN-v2 §3.5, P0.7, G9a.
