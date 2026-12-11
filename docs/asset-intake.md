# Asset intake rules (G2)

This companion mod ships **no third-party or franchise assets at P0**. These rules are
binding for every later phase that touches `assets/` or references a Prefab ID.

## Hard bans (no-rips / no-logos / no-ingest)

- **No rips.** Do not extract, copy, convert, decompile or bundle game geometry, textures,
  audio, UI art, models or any file from `Cities2_Data`, `.cok` packs, or a mod archive.
- **No logos or insignia.** No Star Wars logos, faction emblems, insignia, named characters
  or named ships. Themed *labels* (naming profiles) are the only franchise-flavoured text,
  and they stay optional behind `mod/mod.json:namingProfile`.
- **No ingest.** Metadata-only capture. Never download, install, copy, convert, decompile,
  bundle, commit or ship any external mod asset, save, prefab, texture, audio, source file
  or derived byte. No hardcoded workshop/mod IDs in shipped code. Screenshots are recorded
  as links only, never fetched into the repo. Any ingested byte fails G2 and G10g.

See PLAN-v2 §5.3 for the full mod-scrape capture checklist and the no-ingest binding rule.

## License preference

1. **CC0 preferred.** Public-domain dedication, no attribution or change-notice duty.
   Still record full evidence (canonical URL, status, UTC fetch time, SHA-256, verbatim
   license, exact author, per-file provenance, derivative note, vanilla fallback).
2. **CC-BY allowed** with two duties that must both be recorded in the ledger:
   - attribute the exact author spelling as published, and link the license;
   - state the changes made to the asset.
   Derivative works are allowed under CC-BY; note this explicitly in `derivative_obligations`.
3. **Everything else requires operator approval** and a clean-room reimplementation.
   GPL-licensed source is research/oracle-only, never linked or vendored. EAW2's
   clean-room license does not grant any Star Wars rights.

## Evidence ledger workflow

`assets/LICENSE-EVIDENCE.md` is the authoritative G2 record. Before any asset ships:

1. Capture the source page/file and record its canonical URL, HTTP status and UTC fetch time.
   Compute SHA-256 over the captured bytes. Never infer or guess these values.
2. Add a complete row between the `ASSET_TABLE_BEGIN` / `ASSET_TABLE_END` markers. All ten
   fields are mandatory. The verbatim license title and machine-readable SPDX id must agree;
   a contradiction fails closed. Remove the `(none ingested)` sentinel when adding a real row.
3. Map every shipped file with per-file provenance (`repo/path <- source/path; ...`).
4. Supply a stable vanilla Prefab ID fallback for every optional fan asset, so the mod works
   with none of the optional content installed.
5. Run `bash scripts/check.sh` (or `python3 scripts/check_license_evidence.py` directly).
   The gate fails closed on any missing field, malformed value or license contradiction.

An empty ledger with the `(none ingested)` sentinel is a valid P0 state and reports
"no third-party assets".
