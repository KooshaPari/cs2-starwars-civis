#!/usr/bin/env python3
"""G6 launch-safety scanner: no direct game-launch pairs in scripts.

Usage:
  python3 tools/scan_for_direct_launch.py [--root REPO]
  python3 tools/scan_for_direct_launch.py --self-test-defect [--root REPO]

Statically scans every .ps1/.py/.cmd/.bat/.sh file in the repo for the game
executable name paired, on the same line or within a three-line window, with a
launch verb. A hit is FAIL (exit 1). Unreadable files, bad config, or a broken
self-test are also FAIL. This tool is compatible with WSII's
`scan_for_direct_launch` name/role. The executable literal is assembled at
runtime so this scanner's own source cannot self-trigger.
"""

from __future__ import annotations

import argparse
import os
import re
import shutil
import sys
import tempfile
from pathlib import Path

GAME_EXE = "Cities2" + ".exe"  # assembled: scanner source must not self-trigger
SCAN_SUFFIXES = {".ps1", ".py", ".cmd", ".bat", ".sh"}
SKIP_DIRS = {
    ".git", "bin", "obj", "artifacts", "__pycache__", "node_modules",
    "decompiled", "decompile", "IlSpy",
}
# A launch verb paired with the executable. Cases covered: Start-Process,
# Process.Start, subprocess.Popen/run/call, os.startfile, cmd /c start,
# ampersand-invocation, and launch/run/open verbs.
LAUNCH_VERBS = [
    r"start[-_ ]?process",
    r"process\.start",
    r"subprocess\.(?:popen|run|call|check_call|check_output)",
    r"os\.startfile",
    r"\b(?:start|launch|run|open|exec|spawn|shell\.execute)\b",
    r"(?<![\w])&(?:\\|\s|\")",
]
SELF_TEST_FILENAME = "di_direct_launch.ps1"
SELF_TEST_LINE = f"Start-Process -FilePath '{GAME_EXE}' -ArgumentList '--mod'"


class ScanError(Exception):
    pass


def iter_script_files(root: str):
    root_path = Path(root)
    for dirpath, dirnames, filenames in os.walk(root_path):
        dirnames[:] = sorted(d for d in dirnames if d not in SKIP_DIRS)
        for filename in sorted(filenames):
            if Path(filename).suffix.lower() not in SCAN_SUFFIXES:
                continue
            full = Path(dirpath) / filename
            try:
                rel = full.relative_to(root_path).as_posix()
            except ValueError as exc:
                raise ScanError(f"cannot relativize {full}: {exc}") from exc
            yield rel, full


def compile_patterns():
    exe = re.escape(GAME_EXE)
    verbs = "|".join(f"(?:{verb})" for verb in LAUNCH_VERBS)
    try:
        return re.compile(exe, re.IGNORECASE), re.compile(verbs, re.IGNORECASE)
    except re.error as exc:  # pragma: no cover - guard against future regex edits
        raise ScanError(f"invalid launch pattern: {exc}") from exc


def scan(root: str) -> list[str]:
    exe_re, verb_re = compile_patterns()
    hits: list[str] = []
    for rel, full in iter_script_files(root):
        try:
            lines = full.read_text(encoding="utf-8", errors="replace").splitlines()
        except OSError as exc:
            raise ScanError(f"cannot read {rel}: {exc}") from exc
        for index, line in enumerate(lines):
            if not exe_re.search(line):
                continue
            window = lines[max(0, index - 2):index + 3]
            if any(verb_re.search(nearby) for nearby in window):
                snippet = line.strip().replace("\t", " ")[:160]
                hits.append(f"{rel}:{index + 1} direct-launch pair text={snippet!r}")
    return sorted(hits)


def defect_injection_self_test(root: str) -> tuple[bool, str]:
    tmp_root = tempfile.mkdtemp(prefix="direct-launch-di-")
    try:
        target = Path(tmp_root) / SELF_TEST_FILENAME
        target.write_text("# clean fixture\n", encoding="utf-8")
        before = scan(tmp_root)
        if before:
            return False, f"fixture dirty before injection: {before[:3]}"
        target.write_text(f"# clean fixture\n{SELF_TEST_LINE}\n", encoding="utf-8")
        during = scan(tmp_root)
        if not any(SELF_TEST_FILENAME in hit for hit in during):
            return False, f"planted direct-launch pair NOT caught: {during[:3]}"
        target.write_text("# clean fixture\n", encoding="utf-8")
        after = scan(tmp_root)
        if after:
            return False, f"fixture dirty after removal: {after[:3]}"
        repo_hits = scan(root)
        if repo_hits:
            return False, f"repo still has direct-launch pairs: {repo_hits[:3]}"
        return True, (
            "planted direct-launch pair caught; removed; rescan clean; repo untouched"
        )
    except (OSError, ScanError) as exc:
        return False, f"self-test error: {exc}"
    finally:
        shutil.rmtree(tmp_root, ignore_errors=True)


def main() -> int:
    parser = argparse.ArgumentParser(description="G6 direct-launch safety scanner")
    parser.add_argument("--root", default=os.getcwd())
    parser.add_argument("--self-test-defect", action="store_true")
    args = parser.parse_args()
    root = os.path.abspath(args.root)

    if args.self_test_defect:
        ok, detail = defect_injection_self_test(root)
        print(f"G6-DEFECT-INJECTION {'PASS' if ok else 'FAIL'} {detail}")
        return 0 if ok else 1

    try:
        hits = scan(root)
    except ScanError as exc:
        print(f"G6 FAIL scan error: {exc}")
        return 2
    if hits:
        print(f"G6 FAIL {len(hits)} direct-launch pair(s)")
        for hit in hits[:50]:
            print(f"  {hit}")
        return 1
    print("G6 PASS zero direct-launch pairs in .ps1/.py/.cmd/.bat/.sh scripts")
    return 0


if __name__ == "__main__":
    sys.exit(main())
