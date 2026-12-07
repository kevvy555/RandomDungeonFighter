# Cut 4 batch 1 — approved W03, W01, G01–G04

Parent #269; branch `feature/procedural-volumetric-world`; predecessor ff565d753dcfad979829bf35d4749648a1c51d2f. User approval 2026-12-07: write all detailed stories then implement; no compilation/test execution/CI/merge. Keep all acceptance open. No MineIT repository changes.

| Order | Story | Scope | Required evidence |
|---|---|---|---|
| 1 | #342 C4.01 W03 | Canonical resident cube union; cache clipping by original source/frame and intersecting keys; retain outside geometry; exterior transitions; local/far ownership | Cross-boundary and ownership-change checks; material/collision coherence; no hidden holes |
| 2 | #343 C4.02 W01 | Native per-part delta publication including added/removed keys; reuse CPU clip/seam and GPU nodes; bounded serial sampling/attach, stale guard and rollback; timing | Dirty-plan contract, measured local first/repeat/expanded edit latency, cancellation |
| 3 | #344 C4.03 G01 | Stable versioned seed, body coordinates, immutable original datum, stable hash in RDF imported province code | Golden hash, order-independent noise, no dependence on runtime string hash |
| 4 | #345 C4.04 G02 | Planet and tectonic regional context, signed proximity, coherent host selection | Context/antipode tests, explicit fallback and calibration |
| 5 | #346 C4.05 G03 | Surface cover handoff, continuous radial horizons, lithology and depth bands, stable IDs, planet-scaled bounds | Ordered layers and erosion, original depth and point consistency |
| 6 | #347 C4.06 G04 | Basic fold/fault/uplift, on-demand lab point/column inspection, provenance and timings | Deformation tests, local tab/coordinate checks; no production integration |

## Architectural decisions
- Canonical edit ledger and 1024 m position segmentation retained. Terrain occupancy and geological material are distinct. No generation from discovery, view, cache eviction or render origin.
- Preserve Cut 3 1 m edit lattice initially; investigate 4 m base approximation with optional exact baseline or conservative error strategy. No adaptive resolution W02 or new planetary LOD architecture W04.
- Geological original radial elevation and weathered cover may follow original surface, older strata are independently generated and clipped by erosion. Bounded coherent regional fields; use stable body-fixed direction, not cube face or mutable depth. Existing cover/province/tectonic definitions reused. Rock type is lithology, not invented SubstanceId. G05+ deposits/grade/extraction and G09 full visualisation deferred.
- Use the imported MineIT source and existing Stage 5 reference DES-WORLD-006/025 from MineIT-Desktop f9d66000a0f1ff72338076aefb2a746177511c9c. Depth bands are 0, 50, 2000 m; reference 500 km not playable commitment. Thickness/deformation calibrations provisional and planet-size-scaled; no fluid or pressure simulation.
- Validate with explicit Geology tab column/point query; no automatic underground queries during surface generation. Keep core reusable and laboratory isolated.
- Author focused regressions and preserve existing tests. No tests or builds executed; review actual changes and report incomplete acceptance.
