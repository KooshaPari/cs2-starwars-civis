# Gate ledger (P0.6 skeleton)

Fail-closed harness: `scripts/check.sh` (bash on mac).

| Gate | Status in this repo | Owner lane |
|---|---|---|
| G1 Manifest/schema | NOT_RUN | P0.4 |
| G2 Asset evidence | NOT_RUN | P0.3 |
| G3 Core tests | IMPLEMENTED (net8.0) | P0.2 |
| G4 Invariants | IMPLEMENTED via Headless.Tests | P0.2 |
| G5 Save/load | IMPLEMENTED via Headless.Tests | P0.2 |
| G6 Launch safety | NOT_RUN | P0.5 |
| G7 No-space (land mode) | NOT_RUN (P0-seam assertion in tests is not the full lint) | P0.5 |
| DI Defect injection | SCAFFOLD ONLY | P0.6, expanded in P0.5/P0.8 |
| G8 Live evidence | NOT_APPLICABLE on mac (desk-win via cs2ctl only) | later |
| G9-G12 | NOT_RUN (reserved) | P0.7-P0.12 / P3.5 / P4 |

No gate is marked PASS without a checker that actually ran. A feature with only headless
gates is reported as "headless-verified only", never "working in game".
