#!/usr/bin/env python3
"""Fail-closed G2 license-evidence checker for assets/LICENSE-EVIDENCE.md.

Reads ONLY the table between the ASSET_TABLE_BEGIN / ASSET_TABLE_END markers.
An empty table is valid and reported as "no third-party assets". Any data row
with a missing/invalid field or a license-title vs machine-ID contradiction is
a FAIL. No network access, no asset downloads, no file hashing of assets.

Usage: python3 scripts/check_license_evidence.py [path/to/LICENSE-EVIDENCE.md]

Exit: 0 = PASS, 1 = FAIL.
"""

from __future__ import annotations

import datetime
import os
import re
import sys

COLUMNS = [
    "canonical_url",
    "http_status",
    "fetched_utc",
    "sha256",
    "license_verbatim",
    "author_exact",
    "license_machine",
    "file_provenance",
    "derivative_obligations",
    "vanilla_fallback_prefab",
]
BEGIN = "<!-- ASSET_TABLE_BEGIN -->"
END = "<!-- ASSET_TABLE_END -->"
SENTINEL = "(none ingested)"
ALLOWED_SPDX = {"CC0-1.0", "CC-BY-4.0", "CC-BY-3.0"}
SEP_RE = re.compile(r"^:?-{3,}:?$")
SHA_RE = re.compile(r"^[0-9a-f]{64}$")
UTC_RE = re.compile(r"^\d{4}-\d{2}-\d{2}T\d{2}:\d{2}:\d{2}Z$")
STATUS_RE = re.compile(r"^\d{3}$")


def parse_table(text, errors):
    """Return data rows (list of dict), appending structural errors."""
    lines = text.splitlines()
    begin = [i for i, line in enumerate(lines) if line.strip() == BEGIN]
    end = [i for i, line in enumerate(lines) if line.strip() == END]
    if len(begin) != 1 or len(end) != 1 or begin[0] >= end[0]:
        errors.append(
            "missing, duplicated or out-of-order %s / %s markers" % (BEGIN, END)
        )
        return []
    body = [
        line.strip()
        for line in lines[begin[0] + 1 : end[0]]
        if line.strip().startswith("|")
    ]
    if len(body) < 2:
        errors.append("checked table has no header/separator rows")
        return []

    def cells(line):
        return [cell.strip() for cell in line.strip().strip("|").split("|")]

    header = cells(body[0])
    if header != COLUMNS:
        errors.append("checked table header %r does not match required schema %r" % (header, COLUMNS))
        return []
    separator = cells(body[1])
    if len(separator) != len(COLUMNS) or not all(SEP_RE.match(c) for c in separator):
        errors.append("checked table separator row is malformed")
        return []

    rows = []
    for index, line in enumerate(body[2:], start=1):
        parts = cells(line)
        if len(parts) != len(COLUMNS):
            errors.append("data row %d has %d cells, expected %d (unescaped '|'?)" % (index, len(parts), len(COLUMNS)))
            continue
        rows.append((index, dict(zip(COLUMNS, parts))))
    return rows


def expected_spdx(verbatim):
    """Infer the SPDX family from the verbatim title. None = unrecognised."""
    low = verbatim.lower()
    if "cc0" in low or "creative commons zero" in low or "public domain" in low:
        return "CC0-1.0"
    if "attribution" in low or "cc-by" in low or "cc by" in low:
        if "4.0" in low:
            return "CC-BY-4.0"
        if "3.0" in low:
            return "CC-BY-3.0"
        return "CC-BY-VERSION_UNSPECIFIED"
    return None


def check_row(index, row, errors):
    label = "row %d" % index

    # 1. Every field must be present and non-empty.
    missing = [name for name in COLUMNS if not row[name]]
    if missing:
        errors.append("%s missing required field(s): %s" % (label, ", ".join(missing)))
        return

    # 2. Field-level formats.
    if not row["canonical_url"].startswith("https://"):
        errors.append("%s canonical_url must be an https:// URL" % label)
    if not STATUS_RE.match(row["http_status"]) or not (100 <= int(row["http_status"]) <= 599):
        errors.append("%s http_status must be an integer 100-599" % label)
    if not UTC_RE.match(row["fetched_utc"]):
        errors.append("%s fetched_utc must be YYYY-MM-DDTHH:MM:SSZ" % label)
    else:
        try:
            datetime.datetime.strptime(row["fetched_utc"], "%Y-%m-%dT%H:%M:%SZ")
        except ValueError:
            errors.append("%s fetched_utc is not a real UTC date/time" % label)
    if not SHA_RE.match(row["sha256"]):
        errors.append("%s sha256 must be 64 lowercase hex characters" % label)
    if row["license_machine"] not in ALLOWED_SPDX:
        errors.append("%s license_machine is not an allowed SPDX id %s" % (label, sorted(ALLOWED_SPDX)))
    for entry in row["file_provenance"].split(";"):
        if "<-" not in entry or not all(part.strip() for part in entry.split("<-", 1)):
            errors.append("%s file_provenance entry is not a '<- source' mapping: %r" % (label, entry))
    if not row["vanilla_fallback_prefab"].startswith("Prefab:"):
        errors.append("%s vanilla_fallback_prefab must be a Prefab: ID" % label)

    # 3. License title vs machine-readable field must agree (fail closed on contradiction).
    inferred = expected_spdx(row["license_verbatim"])
    if inferred is None:
        errors.append("%s license_verbatim is not a recognised CC0/CC-BY title" % label)
    elif inferred == "CC0-1.0" and row["license_machine"] != "CC0-1.0":
        errors.append(
            '%s license contradiction: verbatim "%s" implies CC0-1.0 but license_machine is %s'
            % (label, row["license_verbatim"], row["license_machine"])
        )
    elif inferred.startswith("CC-BY") and not row["license_machine"].startswith("CC-BY"):
        errors.append(
            '%s license contradiction: verbatim "%s" implies CC-BY but license_machine is %s'
            % (label, row["license_verbatim"], row["license_machine"])
        )
    elif inferred in ("CC-BY-3.0", "CC-BY-4.0") and row["license_machine"] != inferred:
        errors.append(
            '%s license contradiction: verbatim "%s" implies %s but license_machine is %s'
            % (label, row["license_verbatim"], inferred, row["license_machine"])
        )

    # 4. CC-BY needs attribution + changes notice.
    if row["license_machine"].startswith("CC-BY"):
        note = row["derivative_obligations"].lower()
        if not ("credit" in note or "attribution" in note):
            errors.append("%s CC-BY derivative_obligations must state attribution/credit" % label)
        if "change" not in note:
            errors.append("%s CC-BY derivative_obligations must state changes made" % label)


def main(argv):
    default = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "assets", "LICENSE-EVIDENCE.md")
    path = argv[1] if len(argv) > 1 else default
    errors = []
    try:
        with open(path, "r", encoding="utf-8") as handle:
            text = handle.read()
    except OSError as exc:
        print("G2 LICENSE EVIDENCE: FAIL - cannot read %s (%s)" % (path, exc))
        return 1

    all_rows = parse_table(text, errors)
    rows = []
    for index, row in all_rows:
        if row["canonical_url"] == SENTINEL:
            if any(row[name] for name in COLUMNS[1:]) or len(all_rows) != 1:
                errors.append("sentinel '%s' must be the only data row and have no other values" % SENTINEL)
            else:
                continue
        rows.append((index, row))

    if not errors and not rows:
        print("G2 LICENSE EVIDENCE: PASS - no third-party assets (ledger table empty; none ingested)")
        return 0

    for index, row in rows:
        check_row(index, row, errors)

    if errors:
        print("G2 LICENSE EVIDENCE: FAIL - %d problem(s) in %s" % (len(errors), path))
        for error in errors:
            print("  - %s" % error)
        print("  RULE: every shipped third-party file needs a complete, non-contradictory evidence row.")
        return 1

    print("G2 LICENSE EVIDENCE: PASS - %d asset row(s) complete and non-contradictory" % len(rows))
    return 0


if __name__ == "__main__":
    sys.exit(main(sys.argv))
