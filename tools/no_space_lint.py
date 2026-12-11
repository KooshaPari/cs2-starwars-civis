#!/usr/bin/env python3
"""G7 phase-scoped no-space lint (P0.5/P0.8).

Usage:
  python3 tools/no_space_lint.py --mode land [--root REPO] [--config PATH]
  python3 tools/no_space_lint.py --mode space [--root REPO] [--config PATH]
  python3 tools/no_space_lint.py --self-test-defect [--root REPO] [--config PATH]

Semantics:
  mode=land  -> explicit ban-path list + explicit land pattern list, plus global
                portal/teleport/custody-shortcut ban. PASS or FAIL.
  mode=space -> reserved and UNDEFINED until P4 kickoff (G12). Prints NOT_RUN
                and exits 0; it must never print PASS.
  self-test  -> inject a forbidden token into an isolated scratch copy, prove
                it is caught by the same scanner, remove it, prove clean, then
                verify the original repo is untouched. No repo source mutated.

Fail-closed: any config error, missing config, compile error, or scan error is
FAIL with a non-zero exit code. Space mode is the sole NOT_RUN path.
"""

from __future__ import annotations

import argparse
import json
import os
import re
import shutil
import sys
import tempfile

SCAN_EXTENSIONS = {
    ".cs", ".py", ".ps1", ".cmd", ".bat", ".sh", ".json", ".md",
    ".props", ".targets", ".csproj", ".sln", ".toml", ".yml", ".yaml", ".txt",
}
SKIP_DIRS = {
    ".git", "bin", "obj", "artifacts", "__pycache__", "node_modules",
    "decompiled", "decompile", "IlSpy",
}
SELF_TEST_TOKEN = "CIVIS_DOMAIN_SPACE_SELFTEST_DEFECT"
SELF_TEST_SCAN_PATH = "src/bridge/selftest_no_space_defect.cs"


class LintError(Exception):
    pass


def load_config(root: str, config_path: str | None) -> dict:
    path = config_path or os.path.join(root, "tools", "no_space_lint.config.json")
    try:
        with open(path, "r", encoding="utf-8") as handle:
            cfg = json.load(handle)
    except (OSError, ValueError) as exc:
        raise LintError(f"cannot load lint config {path}: {exc}") from exc

    required = ("version", "space_mode", "land_ban_paths", "allowlist",
                "land_patterns", "global_patterns")
    missing = [key for key in required if key not in cfg]
    if missing:
        raise LintError(f"lint config missing required keys: {missing}")
    if not isinstance(cfg["land_ban_paths"], list) or not cfg["land_ban_paths"]:
        raise LintError("lint config land_ban_paths must be a non-empty explicit list")
    if not isinstance(cfg["allowlist"], list):
        raise LintError("lint config allowlist must be a list")
    if not isinstance(cfg["land_patterns"], list) or not cfg["land_patterns"]:
        raise LintError("lint config land_patterns must be a non-empty explicit list")
    if not isinstance(cfg["global_patterns"], list) or not cfg["global_patterns"]:
        raise LintError("lint config global_patterns must be a non-empty explicit list")
    if cfg["space_mode"] != "reserved_undefined":
        raise LintError("space_mode must be 'reserved_undefined' until P4 G12 defines it")

    for key in ("land_patterns", "global_patterns"):
        for pattern in cfg[key]:
            try:
                re.compile(pattern)
            except re.error as exc:
                raise LintError(f"invalid regex in {key}: {pattern!r}: {exc}") from exc
    for entry in cfg["allowlist"]:
        if not isinstance(entry, dict) or "path" not in entry or "reason" not in entry:
            raise LintError(f"invalid allowlist entry: {entry!r}")
    return cfg


def iter_files(root: str, ban_paths: list[str]):
    seen = set()
    for ban in ban_paths:
        base = os.path.normpath(os.path.join(root, ban))
        if not os.path.isdir(base):
            continue
        for dirpath, dirnames, filenames in os.walk(base):
            dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIRS)
            for filename in sorted(filenames):
                if os.path.splitext(filename)[1].lower() not in SCAN_EXTENSIONS:
                    continue
                full = os.path.join(dirpath, filename)
                rel = os.path.relpath(full, root).replace(os.sep, "/")
                if rel in seen:
                    continue
                seen.add(rel)
                yield rel, full


def allowlisted(rel: str, cfg: dict) -> str | None:
    for entry in cfg["allowlist"]:
        allowed = entry["path"].replace("\\", "/")
        if rel == allowed or rel.startswith(allowed.rstrip("/") + "/"):
            return entry["reason"]
    return None


def scan(root: str, cfg: dict, mode: str) -> list[str]:
    """Return violation strings. Mode is 'land' only; space mode is NOT_RUN."""
    land_re = [re.compile(p) for p in cfg["land_patterns"]]
    global_re = [re.compile(p) for p in cfg["global_patterns"]]
    violations = []
    for rel, full in iter_files(root, cfg["land_ban_paths"]):
        try:
            with open(full, "r", encoding="utf-8", errors="replace") as handle:
                for lineno, line in enumerate(handle, 1):
                    for label, compiled in (("G7-LAND", land_re), ("G7-GLOBAL", global_re)):
                        for pattern in compiled:
                            if pattern.search(line):
                                reason = allowlisted(rel, cfg)
                                if reason:
                                    continue
                                snippet = line.strip().replace("\t", " ")[:160]
                                violations.append(
                                    f"{label} {rel}:{lineno} pattern={pattern.pattern!r} "
                                    f"text={snippet!r}"
                                )
        except OSError as exc:
            raise LintError(f"cannot scan {rel}: {exc}") from exc
    return sorted(violations)


def defect_injection_self_test(root: str, cfg: dict) -> tuple[bool, str]:
    """Prove token is caught in an isolated copy, then removed, with repo untouched."""
    tmp_root = tempfile.mkdtemp(prefix="no-space-lint-di-")
    try:
        target = os.path.join(tmp_root, SELF_TEST_SCAN_PATH)
        os.makedirs(os.path.dirname(target), exist_ok=True)
        with open(target, "w", encoding="utf-8") as handle:
            handle.write("// defect injection fixture\n")
        before = scan(tmp_root, cfg, "land")
        if before:
            return False, f"fixture was dirty before injection: {before[:3]}"

        with open(target, "a", encoding="utf-8") as handle:
            handle.write(f"// planted: {SELF_TEST_TOKEN}\n")
        during = scan(tmp_root, cfg, "land")
        caught = [v for v in during if SELF_TEST_TOKEN in v]
        if not caught:
            return False, f"planted token was NOT caught: {during[:3]}"

        with open(target, "w", encoding="utf-8") as handle:
            handle.write("// defect injection fixture\n")
        after = scan(tmp_root, cfg, "land")
        if after:
            return False, f"fixture still dirty after removal: {after[:3]}"

        repo_verify = scan(root, cfg, "land")
        if repo_verify:
            return False, f"repo dirty after self-test: {repo_verify[:3]}"
        return True, (
            f"planted {SELF_TEST_TOKEN} caught ({caught[0].split(' ')[0]}); "
            "removed; rescan clean; repo untouched"
        )
    except (OSError, LintError) as exc:
        return False, f"self-test error: {exc}"
    finally:
        shutil.rmtree(tmp_root, ignore_errors=True)


def main() -> int:
    parser = argparse.ArgumentParser(description="G7 phase-scoped no-space lint")
    parser.add_argument("--mode", choices=("land", "space"), default="land")
    parser.add_argument("--root", default=os.getcwd())
    parser.add_argument("--config")
    parser.add_argument("--self-test-defect", action="store_true")
    args = parser.parse_args()

    root = os.path.abspath(args.root)
    try:
        cfg = load_config(root, args.config)
    except LintError as exc:
        print(f"G7 FAIL config: {exc}")
        return 2

    if args.self_test_defect:
        ok, detail = defect_injection_self_test(root, cfg)
        print(f"G7-DEFECT-INJECTION {'PASS' if ok else 'FAIL'} {detail}")
        return 0 if ok else 1

    if args.mode == "space":
        # G7(mode=space) is reserved and UNDEFINED until the P4 entry gate G12.
        # It must never be reported as PASS and must not scan land paths as a
        # substitute for an undefined contract.
        print(
            "G7(mode=space) NOT_RUN reserved: contract UNDEFINED until P4 kickoff "
            "(G12); no PASS claimed"
        )
        return 0

    try:
        violations = scan(root, cfg, "land")
    except LintError as exc:
        print(f"G7 FAIL scan error: {exc}")
        return 2
    if violations:
        print(f"G7(mode=land) FAIL {len(violations)} violation(s)")
        for violation in violations[:50]:
            print(f"  {violation}")
        return 1
    print(
        "G7(mode=land) PASS zero forbidden tokens "
        f"(explicit paths={len(cfg['land_ban_paths'])}, "
        f"land_patterns={len(cfg['land_patterns'])}, "
        f"global_patterns={len(cfg['global_patterns'])})"
    )
    return 0


if __name__ == "__main__":
    sys.exit(main())
