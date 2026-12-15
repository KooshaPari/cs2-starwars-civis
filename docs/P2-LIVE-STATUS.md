# P2 Live Status

Consolidated status of the net48 bridge build-and-load lane. Latest proof: `~/CodeProjects/temp/swmod-p2/P2-LIVE-BUILD-v6.md`. Earlier fail-closed history: `~/CodeProjects/temp/swmod-p2/P2-FINAL-REPORT.md`.

## Verdict

**P2 load gate: PASS.** `MOD_LOAD_PROVEN` under the v4 stale-proof protocol, produced by our own lane on 2026-12-15T09:18:49Z. Full ILPP build PASS, repo pushed to public origin, teardown PASS. P2.1-P2.5 behavior evidence is still NOT_PRESENT (the bridge is a load-proof stub, not the feature mod).

**P2 close verdict (operator A, 2026-12-15):** P2 is closed as load-proof complete. The P2.0 API gate remains PARTIAL / NOT PASSED after a broader 23-assembly metadata-only scan (`docs/P2-API-JUDGMENT.md`, raw dump `docs/P2-API-EVIDENCE-v3.txt`): no zone-registration, airport/sortie, network-system, or prefab-initializer endpoint was found. P2.1-P2.5 are BLOCKED and NOT_STARTED, not in progress. This verdict must not be read as feature completion.

## What passed

- `[desk-win]` Full net48 bridge build: exit 0, 0 warnings/errors, after commit `009be81` opted the ECS-free IMod stub out of the CSII ILPP post-processor. `scripts/check.sh` [mac] passes.
- `[desk-win]` Deployed DLL `Cs2StarWarsCivisBridge.dll`, 5,632 B, SHA-256 `1FC56479750C822A212D57A1BD9468B2285D9002771B0E93BCC702521FBAC50F`.
- `[desk-win]` Agent-controlled live load (v6): one-shot interactive-session task ran `cs2ctl launch` -> `play` -> `await-mod`. Steam accepted app 949230 (dowser.exe up), `play` invoked PLAY, Cities2 pid 27944 started after the launch marker. `await-mod` exit 0 with a fresh `[Cs2Bridge] OnLoad exit` at `2026-12-15T09:18:49.972Z`, strictly after marker `2026-12-15T09:16:18.768Z`. Game's own `Modding.log`: `Loaded Cs2StarWarsCivisBridge ... in 26.034ms`.
- `[desk-win]` Teardown: `cs2ctl stop --force` killed only our pid 27944; final `game_pids=[]`, no launcher processes, one-shot task deleted. No direct `Cities2.exe` launch ever.
- `[mac]` Push: origin `https://github.com/KooshaPari/cs2-starwars-civis.git` (public), branch `feat/p2-net48-bridge` tracked to `origin/feat/p2-net48-bridge`.

## What is still unproven / not present

- `[desk-win]` P2.1-P2.5 (skylane, airport, VFX, zone, structural): NOT_PRESENT. The bridge is a load-proof stub (OnLoad enter/exit only). No gameplay behavior, heartbeat ticks, or WSII/Civis leg integration was implemented or tested. The load verdict must not be read as P2.1-P2.5 completion.
- `[verify]` Earlier fail-closed roots remain unproven as causes (launcher non-appearance over ssh/steam://, ILPP `ArgumentNullException('source')` under `CSII_TOOLPATH`). The v6 interactive-session method bypassed the launcher issue; the ILPP issue was fixed by opting the stub out. No deeper cause is asserted as proven.

## History (superseded)

Earlier runs v1-v4 were fail-closed (launcher window not found, Steam ignoring steam:// from a non-interactive session, stale-proof validation). Run v5 (`otter`) failed mid-launch after Steam accepted the launch but before Cities2 started; a read-only leftover check found CLEAN (`P2-LEFTOVER-CHECK.md`). Run v6 produced the proof above. Operator's own 12/13 10:28Z Steam run remains strong observed evidence but was not agent-controlled.

## Driver

`C:\Users\koosh\CodeProjects\War-Skylines-II\tools\cs2ctl.py` (v4 stale-proof, SHA `9bd3d55330e2ae14a38d40ebc4e46446fa5677c73e52b31cb86cff852fe86ca3`) on [desk-win]. Not in this repo; no commits to it. Running `launch`/`play` from a plain ssh session is unreliable; the working method is a one-shot interactive scheduled task under the logged-in user (`/RU koosh /IT`, no password).
