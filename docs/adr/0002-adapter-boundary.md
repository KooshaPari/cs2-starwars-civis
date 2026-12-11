# ADR 0002: Adapter boundary for themed vocabulary (P0-P3.5)

- Status: ACCEPTED (P0 reservation seam; signed by P0 seams lane, 2026-12-11)
- Scope: P0 through P3.5. P4 space-tier implementation is out of scope.
- Related: ADR 0001 (authority), DECISIONS.md D3=B, PLAN-v2 §3.3/§3.5

## Decision

Themed space words are presentation only. In P0-P3.5 they may appear **only** as:

1. Strings placed in `world.Events` (event/FX text), and
2. On-map route aliases for finite `RouteNetwork` legs between physical
   `BaseSiteState` nodes with tile and world positions.

Every referenced place, ship, starport or lane resolves to an existing on-map
entity processed by the land/naval/air engines and the convoy custody/escrow
pipeline. No themed word creates a simulated theater or a second domain.

Explicitly forbidden in land paths (enforced by `G7(mode=land)`):
`HyperspaceEngine`, off-map coordinates/positions/world vectors, new shield or
HP stat fields, `CIVIS_DOMAIN_SPACE_*`, galactic HUD/map, orbital bombardment,
EAW/FoC Alamo loader imports, teleport/portal commands, and off-map custody
shortcuts. Portal, teleport and custody-shortcut bans are global in both G7
modes; `G7(mode=space)` remains undefined until P4 (G12).

## Naming profile (D3=B profile switch)

D3=B keeps themed names everywhere but behind `mod/mod.json:namingProfile`
(`starwars` / `generic`, profiles under `docs/naming/`). The profile switch
changes **fan-layer metadata and labels only**, never core semantics: no enum,
field, handler, save key or engine rule changes when the profile flips. A themed
route alias still maps to the same finite on-map legs and the same command
envelope. No logos, insignia or ripped assets are part of this boundary.

## Rationale

P4 may add a real galactic graph that settles into physical convoys. Keeping
themed words in event strings and route aliases now avoids adapters that assume
off-map travel, custody bypass or a second authority, which would need rewriting
at P4 (PLAN-v2 §3.3, space-tier audit §3).

Signature: `swmod-p0-seams / jcode`, 2026-12-11.
