# P1 real CC0 assets: captured evidence

Operator authorization: explicit at 2026-12-11T05:29Z (Q2=B). This note records the
first real-asset P1 acquisition. It adds evidence and a manifest only. No binary
bytes are committed to git; all downloaded bytes stay in scratch.

## Rules observed

- Sources: CC0 only, from Kenney (canonical asset page) and Poly Haven (site-wide
  CC0 license plus per-asset author metadata). No Star Wars logos, names,
  characters, ships or rips. No `.cok`, game extraction or decompiled content.
- Core IDs are opaque (`civis.p1.*`); franchise-flavoured naming stays in the
  optional external naming profile (D3=B) and does not appear here.
- All rows in `assets/LICENSE-EVIDENCE.md` are complete and G2-verified.
- Everything live (placement, service, traffic, zones, frame time) stays deferred
  to a desk-win `cs2ctl` gate. This lane claims no live evidence.

## Capture log

| Evidence key | Canonical URL | HTTP | UTC | Captured SHA-256 | Author exact | License verbatim | SPDX |
|---|---|---|---|---|---|---|---|
| `cc0-kenney-space-kit-sample` | https://kenney.nl/assets/space-kit?x=1 | 200 | 2026-12-11T05:32:42Z | `4f4dddb2712e10baa863107d1c3e70f3b8edaab5e106dae963239bbde5f1bfcf` | Kenney | CC0 License | CC0-1.0 |
| `cc0-polyhaven-modular-fort-01` | https://polyhaven.com/license | 200 | 2026-12-11T05:31:43Z | `d41a58a5e6cf041cf7a1a770054d7885073a3ebba07e8216aa289c4c4db71c2b` | Rico Cilliers (from https://api.polyhaven.com/info/modular_fort_01) | CC0 | CC0-1.0 |
| `cc0-polyhaven-fire-hydrant` | https://polyhaven.com/license | 200 | 2026-12-11T05:31:43Z | `d41a58a5e6cf041cf7a1a770054d7885073a3ebba07e8216aa289c4c4db71c2b` | Gonçalo Felício (from https://api.polyhaven.com/info/fire_hydrant) | CC0 | CC0-1.0 |

Kenney page text: `3D Space Kit CC0 License`, with the CC0 link pointing at
`https://creativecommons.org/publicdomain/zero/1.0/`. Direct archive download is
behind a signed-link endpoint that returns 403 to automation, so no archive was
fetched. The sample PNG linked from the canonical page was captured instead.

Poly Haven license page text: `Our assets are all licensed as CC0, which is
effectively Public Domain even in jurisdictions that do not support the Public
Domain.` The page also states no credit or attribution is required.

## Downloaded files (scratch only, never committed)

| File | Source URL | HTTP | UTC | SHA-256 |
|---|---|---|---|---|
| `~/CodeProjects/temp/swmod-p1/assets/files/kenney-space-kit-sample.png` | https://kenney.nl/media/pages/assets/space-kit/28e67de6d9-1677698968/sample.png | 200 | 2026-12-11T05:33:41Z | `5a5286df1b4a7719bd184db5ad14f3be93c5f65da224671cde01a1f191f846b3` |
| `~/CodeProjects/temp/swmod-p1/assets/files/modular_fort_01.bin` | https://dl.polyhaven.org/file/ph-assets/Models/gltf/8k/modular_fort_01/modular_fort_01.bin | 200 | 2026-12-11T05:34:19Z | `de86e71af4cd5b37006914a8e7ae7de59b245b73364317f1886285a6aa797f57` |
| `~/CodeProjects/temp/swmod-p1/assets/files/fire_hydrant.bin` | https://dl.polyhaven.org/file/ph-assets/Models/gltf/8k/fire_hydrant/fire_hydrant.bin | 200 | 2026-12-11T05:34:19Z | `a3c7ed023bc4aff190902764326e7f83ae1a108f6bac2a1b637c38a8e03eb516` |
| `~/CodeProjects/temp/swmod-p1/assets/evidence/polyhaven-info-modular_fort_01.json` | https://api.polyhaven.com/info/modular_fort_01 | 200 | 2026-12-11T05:33:42Z | `07d41d8f3e588978b007524ed524456860273de39efe94a4da70960a1e18280f` |
| `~/CodeProjects/temp/swmod-p1/assets/evidence/polyhaven-files-modular_fort_01.json` | https://api.polyhaven.com/files/modular_fort_01 | 200 | 2026-12-11T05:33:42Z | `3cd24326d799f839448923692664b2681b6d08f3eb1dd950366db924cf967e4b` |
| `~/CodeProjects/temp/swmod-p1/assets/evidence/polyhaven-info-fire_hydrant.json` | https://api.polyhaven.com/info/fire_hydrant | 200 | 2026-12-11T05:33:42Z | `8e724b1048f07dd506d0f68bfd5773f76842b1f5e22ded1792261cd68ed4f9fc` |
| `~/CodeProjects/temp/swmod-p1/assets/evidence/polyhaven-files-fire_hydrant.json` | https://api.polyhaven.com/files/fire_hydrant | 200 | 2026-12-11T05:33:42Z | `c164b0d0570ac2d713628d95c6b59bf52d0676f597a1e91f4a211f3eb44878ac` |

## Manifest mapping

`manifests/p1_assets.json` contains three content rows: P1.1 civic, P1.1 police
(A+, `wiringRef` -> `civis.p1.civic_office_a`), and P1.1/P1.6 generic service.
Each hash is the SHA-256 of the captured file above. Service tags and vanilla
fallback IDs are declarative only. The synthetic fixture remains untouched and
never receives an evidence row.

P1.2 vehicle, P1.3 vessel, P1.4 decorative skylane, P1.5 airport and P1.7 pack
removal stay unshipped in this lane: no clearly CC0 small generic source was
captured for those categories within the bounded fetch budget, and a missing
asset must never be fabricated. Each remains deferred to a later authorized lane
with a desk-win `cs2ctl` gate.
