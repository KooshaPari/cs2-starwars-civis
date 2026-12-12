# P2 Live Status (FAIL-CLOSED)

Consolidated status of the net48 bridge build-and-load lane (operator choice C).
Full report: `~/CodeProjects/temp/swmod-p2/P2-FINAL-REPORT.md`.

## What passed

- `[desk-win]` C# compile of the net48 bridge: `Cs2StarWarsCivisBridge.dll`, 5,632 B, SHA-256 `1FC56479750C822A212D57A1BD9468B2285D9002771B0E93BCC702521FBAC50F`.
- `[desk-win]` Teardown: `cs2ctl stop` returned `not running`; final `game_pids=[]`, `mod_log_present=false`. No direct `Cities2.exe` launch ever.

## What failed / is unproven

- `[desk-win]` Full ILPP build: exit 1. Desk `CSII_TOOLPATH` routed repo props into the game ILPP chain; `Unity.Entities.CodeGen` threw `ArgumentNullException('source')`, then `MSB3073` (ModPostProcessor exit -1).
- `[desk-win]` Live OnLoad: **MOD_LOAD_NOT_PROVEN**. Corrected rerun (wrapper cap 300s > driver `--timeout 180`): `launch` via `steam://rungameid/949230` exit 0; `play --timeout 180` DRIVER EXIT 3 (`launcher window not found`, 182.2s); `await-mod --timeout 180` DRIVER EXIT 3 (`timeout waiting for mod OnLoad`, 180.3s); `bridge.log` absent before and after; no `OnLoad exit`; heartbeat `GameSimulation=0 LateUpdate=0`.
- `[desk-win]` P2.1-P2.5 (skylane, airport, VFX, zone, structural): NOT_PRESENT. No behavior evidence fabricated.
- `[mac]` Push: BLOCKED. No git remote configured (`git push` exit 128). Branch `feat/p2-net48-bridge` is local-only.

## Verdict

P2 FAIL-CLOSED: MOD_LOAD_NOT_PROVEN, full ILPP build FAIL, push BLOCKED, teardown PASS, P2.1-P2.5 NOT_PRESENT.

## Open operator decisions

1. `[mac]` Where to push `feat/p2-net48-bridge` (no remote configured).
2. `[desk-win]` Launcher window never appeared; further live runs are not useful until the Paradox launcher is reachable.
3. `[desk-win]` `cs2ctl.py` patch left applied (hash `1E5E3CC9...05B2`) with backup `cs2ctl.py.bak-p2-bridge` (original `0A2FF54D...A8ED86`): keep or revert.

`[verify]` marks unresolved root-cause questions (launcher non-appearance vs ILPP failure vs mod enablement); no deeper cause is asserted as proven.
