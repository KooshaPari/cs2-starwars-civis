# ADR 0001: Authority boundary (P0-P3.5; P4 deferred)

- Status: ACCEPTED (P0 reservation seam; signed by P0 seams lane, 2026-12-11)
- Scope: P0 through P3.5 of the CS2 Star Wars companion mod
- Decision owner: P0 seams lane (`swmod-p0-seams`), operator delegating implementation
- Supersedes: nothing. Amendment required to change.

## Decision

For P0-P3.5 there is exactly one authoritative warfare-state owner:
`CivisWorldState` from the pinned `Wsii.Civis.Core` commit. All mutations must go
through `CivisCommandEnvelope` (`Schema="civitas.p1.command"`, `Version=1`,
stable `CommandId`, correct `ExpectedRevision`, `RequestedTick >= CurrentTick`)
and `AdmitAndApply`; private/internal appliers are never called directly. Gated
actions use the existing static engines (`LandCombatEngine`, `NavalEngine`,
`AirCombatEngine`, `ConvoyService`, `DiplomacyEngine`, `LordAiPlanner`), with
`AssertAllInvariants()` after every mutation and ledger zero-sum preserved.

This companion mod is a thin adapter and metadata consumer. It does not own a
second state, does not write directly into core dictionaries, and does not
reimplement money, FIFO/escrow, recipes, freight or command admission.

The EAW2 Rust core is reference material and an optional **offline** determinism
oracle only. It is never a runtime dependency, never loaded by the game-facing
bridge, and never an authority for in-game state. Alamo loaders, the Lua VM and
space-domain code are not imported (G7 land-mode ban).

## P4 options (deferred, not chosen here)

The D1=C post-MVP space tier requires a separate authority decision at P4
kickoff (G12). Two options remain open and are deliberately undecided:

1. Extend `CivisWorldState` with a new space domain module and a deliberate
   `SaveFormatVersion` bump, with tests and invariants.
2. Run a separate reconciled service with a documented authority boundary,
   explicit custody settlement into physical convoys, and no portal or
   off-map custody shortcuts.

Either option requires a signed P4 ADR and the operator-approved guardrail
amendment before any P4 implementation. This ADR does not authorize P4 work.

## Enforcement

- G4/G5: invariants and keyed roundtrip via the pinned core tests.
- G7(mode=land): no space-domain tokens, imports or shortcuts in land paths.
- G9d: this signed ADR must be present and unchanged; no second authority may
  be introduced in code before the P4 ADR is signed.

Signature: `swmod-p0-seams / jcode`, 2026-12-11. Acceptance is recorded in
`docs/gate-ledger.md` (G9d); no live-game claim is made here.
