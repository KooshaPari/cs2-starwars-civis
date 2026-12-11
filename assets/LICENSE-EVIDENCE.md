# Asset License Evidence (G2 ledger)

Fail-closed evidence ledger for every third-party asset shipped by this companion mod.
This file is the authoritative G2 record referenced by `scripts/check.sh`.

**Policy at P0: no third-party assets are ingested.** No ripped game geometry, textures,
audio, logos, insignia, named characters/ships, or mod bytes. See `docs/asset-intake.md`.

## Evidence schema

Every real data row in the table below MUST supply all ten fields. An empty cell, a
missing cell, an unparseable value, or a contradiction between the verbatim license title
and the machine-readable SPDX identifier is a **FAIL**.

| Column | Meaning |
|---|---|
| `canonical_url` | Canonical source URL (https), including mod/page id if applicable. Captured, never inferred. |
| `http_status` | HTTP status code observed at capture (integer, 100-599). |
| `fetched_utc` | Capture time in UTC, ISO-8601 `YYYY-MM-DDTHH:MM:SSZ`. |
| `sha256` | SHA-256 of the captured page/file bytes (64 lowercase hex characters). Hash the capture, not a guess. |
| `license_verbatim` | Verbatim license string/title as published. Do not paraphrase. |
| `author_exact` | Exact author/publisher spelling as published. Do not normalize. |
| `license_machine` | Machine-readable SPDX identifier. Permitted here: `CC0-1.0`, `CC-BY-4.0`, `CC-BY-3.0`. |
| `file_provenance` | Per-file mapping: exact shipped repository path <- exact source path/asset. Use `; ` between entries, never `|`. |
| `derivative_obligations` | Attribution/changes-notice duties and whether derivative output is allowed. CC-BY requires author credit + statement of changes. |
| `vanilla_fallback_prefab` | Stable vanilla Prefab ID used when the optional fan asset is not installed. |

Notes:

- The `sha256` is computed over the captured evidence bytes (page or file) at `fetched_utc`.
  If the source changes, capture again and record a new row; never reuse a stale hash.
- `license_verbatim` and `license_machine` must agree. A row claiming a CC0 title with a
  `CC-BY-4.0` machine field (or vice versa) fails closed.
- An empty table is a valid P0 state and is reported as "no third-party assets".

## Worked EXAMPLE (illustrative only, NOT a claimed real asset)

The row below is a format illustration. It is deliberately placed outside the checked
table so it is never counted as evidence. Do not treat these values as a real capture.

```
canonical_url:            https://example.invalid/mods/fictional-housing-skid
http_status:              200
fetched_utc:              2026-12-11T00:00:00Z
sha256:                   0000000000000000000000000000000000000000000000000000000000000000
license_verbatim:         Creative Commons Attribution 4.0 International
author_exact:             Example Author (fictional)
license_machine:          CC-BY-4.0
file_provenance:          assets/example/fictional-housing-skid.png <- fictional-housing-skid/source/skin.png
derivative_obligations:   CC-BY: credit "Example Author (fictional)", link license, state changes made; derivatives allowed.
vanilla_fallback_prefab:  Prefab:Vanilla/Housing/GenericResidential
```

Rendered the same way as a real row (still an example, never ingested):

| canonical_url | http_status | fetched_utc | sha256 | license_verbatim | author_exact | license_machine | file_provenance | derivative_obligations | vanilla_fallback_prefab |
|---|---|---|---|---|---|---|---|---|---|
| https://example.invalid/mods/fictional-housing-skid | 200 | 2026-12-11T00:00:00Z | 0000000000000000000000000000000000000000000000000000000000000000 | Creative Commons Attribution 4.0 International | Example Author (fictional) | CC-BY-4.0 | assets/example/fictional-housing-skid.png <- fictional-housing-skid/source/skin.png | CC-BY: credit "Example Author (fictional)", link license, state changes made; derivatives allowed. | Prefab:Vanilla/Housing/GenericResidential |

## Current third-party assets (checked table)

At P0 this table is empty. The checker reads only the region between the
`ASSET_TABLE_BEGIN` / `ASSET_TABLE_END` markers.

<!-- ASSET_TABLE_BEGIN -->
| canonical_url | http_status | fetched_utc | sha256 | license_verbatim | author_exact | license_machine | file_provenance | derivative_obligations | vanilla_fallback_prefab |
|---|---|---|---|---|---|---|---|---|---|
| (none ingested) | | | | | | | | | |
<!-- ASSET_TABLE_END -->

Status: **none ingested**. Any future asset must be added as a complete row here with
captured evidence before it can be shipped; otherwise G2 fails closed.
