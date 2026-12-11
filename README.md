# CS2 Star Wars Companion Mod (foundation)

Clean companion-mod scaffold for a Cities: Skylines II companion mod that references
`Wsii.Civis.Core` as the sole authoritative warfare state. Star Wars theming lives in an
optional naming layer behind a single manifest switch; the clean core is never copied or
modified here.

Current state: **P0 foundation only, no game content, no gameplay effect**.

## Layout

- `Mod.props`, `Mod.targets` - CS2 Modding Toolchain integration with Unity ILPP enabled.
  The toolchain is supplied by `CSII_TOOLPATH` on the Windows host; on mac these are
  safe no-op imports (no game DLLs are referenced or loaded headlessly).
- `mod/mod.json` - minimal manifest with no hard dependencies. `namingProfile` selects the
  themed vocabulary (`starwars` / `generic`); flip it without touching code or core.
- `src/bridge/` - net48 CS2-facing bridge (placeholder; populated in later lanes).
- `tests/Headless.Tests/` - net8.0 console test harness referencing pinned core.
- `scripts/check.sh` - fail-closed headless gate harness (G1-G7 placeholders).
- `docs/naming/` - naming profile definitions and IP-risk note.

## Core reference policy

`Wsii.Civis.Core` is referenced at pinned commit
`86d59faf42308eed4c2e2cdfd28d262f6a5fd407` (WSII `origin/main` tip, 2026-12-10) via
`ProjectReference` with an absolute path to the existing upstream checkout. No core source
is copied into this repo. No decompiled source, no proprietary `.cok` binaries, no game
DLLs are committed.

## Headless verification (mac)

```
dotnet build tests/Headless.Tests/Headless.Tests.csproj -f net8.0
dotnet test tests/Headless.Tests/Headless.Tests.csproj -f net8.0
bash scripts/check.sh
```

`Cities2.exe` is never launched directly. Live evidence, when eventually required, is
collected only via `cs2ctl` on desk-win.

## Decisions

See `DECISIONS.md` for operator-resolved scope decisions D1/D3/D8/D9/D10.
