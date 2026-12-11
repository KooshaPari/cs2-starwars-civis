#!/usr/bin/env python3
"""P0.9 / G9c: `space.v1` namespace seam test.

Proves the documented doc contract with a standalone keyed-save model:
  * reserved key `space.v1` is empty/absent, never emitted with data
  * empty roundtrip preserves the core sentinel and produces no core diff
  * unknown keys are skipped without changing core state
  * real-core save assertion is NOT_RUN while core lives in an external pinned
    ProjectReference (not in this repo). It is never claimed as PASS.

Exit 0 means the doc-contract checks passed; runtime core assertion is reported
as NOT_RUN. Fail-closed on any contract violation.
"""

from __future__ import annotations

from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
DOC = ROOT / "docs" / "save-namespace.md"
CORE_SENTINEL = "__civis_save_format_version"
CORE_SENTINEL_VALUE = 1
RESERVED_KEY = "space.v1"
RUNTIME_CORE_VERDICT = "NOT_RUN"  # no core save source in this repo; never PASS


def check(condition: bool, message: str, failures: list[str]) -> None:
    if condition:
        print(f"PASS {message}")
    else:
        failures.append(message)
        print(f"FAIL {message}")


def write_keyed_save(space_block: dict | None) -> dict:
    """Standby mod-owned keyed serializer. Reserved block written empty/absent."""
    save = {CORE_SENTINEL: CORE_SENTINEL_VALUE}
    if space_block is not None:
        assert space_block == {"version": 1, "block": {}}, "reserved block must be empty"
        save[RESERVED_KEY] = space_block
    return save


def read_keyed_save(save: dict) -> dict:
    """Skip unknown keys; only touch known core state."""
    core = {}
    for key, value in save.items():
        if key == CORE_SENTINEL:
            core[key] = value
        # Unknown keys, including reserved `space.v1`, are skipped.
    return core


def main() -> int:
    failures: list[str] = []
    print("P0.9 space.v1 namespace seam test")
    if not DOC.is_file():
        print(f"FAIL doc missing: {DOC}")
        return 1
    text = DOC.read_text(encoding="utf-8")
    check(RESERVED_KEY in text, "doc reserves keyed namespace space.v1", failures)
    check("EMPTY/absent" in text or "empty/absent" in text,
          "doc states block is written EMPTY/absent in P0-P3", failures)
    check("stays `1`" in text, "doc keeps core sentinel at 1", failures)
    check("unknown keys are skipped" in text.lower(),
          "doc records unknown-key skip", failures)

    # Empty roundtrip: reserved block absent, then explicitly empty.
    absent = write_keyed_save(None)
    empty = write_keyed_save({"version": 1, "block": {}})
    check(absent.get(CORE_SENTINEL) == CORE_SENTINEL_VALUE,
          "absent block keeps core sentinel=1", failures)
    check(empty.get(CORE_SENTINEL) == CORE_SENTINEL_VALUE,
          "empty block keeps core sentinel=1", failures)
    check(RESERVED_KEY not in absent, "reserved key absent from produced save", failures)
    check(empty[RESERVED_KEY] == {"version": 1, "block": {}},
          "explicit reserved block is empty", failures)

    # Unknown-key skip and no core save diff.
    roundtrip_absent = read_keyed_save(absent)
    roundtrip_empty = read_keyed_save(empty)
    check(roundtrip_absent == roundtrip_empty == {CORE_SENTINEL: CORE_SENTINEL_VALUE},
          "unknown-key skip: reserved key produces no core diff", failures)

    # No emitted domain data: only the two known keys are permitted in the model.
    check(set(empty) == {CORE_SENTINEL, RESERVED_KEY},
          "no extra fields emitted beyond sentinel + reserved block", failures)

    print(f"G9c-runtime-core-save-assertion {RUNTIME_CORE_VERDICT} "
          "(core save source is external pinned ProjectReference; no PASS claimed)")
    if failures:
        print(f"RESULT: FAIL ({len(failures)} doc-contract check(s) failed)")
        return 1
    print("RESULT: PASS doc contract + empty roundtrip + unknown-key skip + no core diff; "
          "runtime core assertion NOT_RUN")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
