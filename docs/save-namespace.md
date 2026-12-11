# `space.v1` save namespace reservation (P0.9)

Status: ACCEPTED reservation seam (P0.9; signed 2026-12-11).

## Contract

Companion metadata lives in the **mod's own keyed save**, never in core records.
We reserve a mod-owned keyed block named `space.v1` with its own version field:

```
<mod-owned keyed save>
  "__civis_save_format_version": 1     # core sentinel, UNCHANGED
  "space.v1": { "version": 1, "block": {} }   # reserved, written EMPTY/absent in P0-P3.5
```

Rules for P0-P3.5:

- The `space.v1` block is reserved in schema/docs only. It is written **empty or
  absent** in produced saves. No fields, handlers, domain data, save emission
  or gameplay effect are added.
- Unknown keys are skipped on load (existing `IKeyedReader` behavior); a future
  reader encountering `space.v1` must skip it without touching core state.
- The core sentinel `__civis_save_format_version` stays `1`. No
  `SaveFormatVersion` bump, no `StrictTagMismatch` drift, no core save diff.
- `tests/test_space_namespace.py` verifies the doc contract, empty/absent
  roundtrip and unknown-key skip in a standalone model. Any assertion against
  real core save code is **NOT_RUN** until core save code is present in this
  repo (it is currently a pinned external `ProjectReference`).

At P4, G12 and the signed P4 ADR decide whether `space.v1` receives real data.
Until then this is a forward-compatibility reservation with zero gameplay
effect (space-tier audit §3; PLAN-v2 §3.5, P0.9, G9c).
