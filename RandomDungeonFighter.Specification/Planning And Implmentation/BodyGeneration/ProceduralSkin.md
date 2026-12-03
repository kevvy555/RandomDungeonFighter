# Shared procedural skin materials

Approved 2026-12-03 in Body Generation POC, feature #100, PR #112, branch feature/body-generation-poc.

- #266: Consolidate UV snake scales and regional rest-space styles into CreatureSurfaceMaterialAdapter. Preserve original snake body settings; adjustable shader relief across other non-clay styles.
- #267: Skin head/jaw/hood/crest/fins using shared rest-space reptilian material. Optional regional overrides use existing material controls. Preserve special eye, tooth, tongue and rattle materials. Snake body generic projection approximates cylindrical rest coordinates; exact facial/body pigment continuity is not part of this checkpoint.
- #268: Native shader/cache/rest-attribute assertions and managed cache regression. Validate shader compile and renderer visually; test all plans and crowd performance before acceptance.

Implementation review: canonical native material adapter owns shader and owner-local cache. Core styles remain renderer-independent. No change to physical displacement or gameplay. Shader relief is view-space normal perturbation, not mesh displacement; no additional vertices. Snake defaults retain original body UV scale formula; face uses rest-space material. Regional snake material-only changes reuse existing native geometry. Native shader compilation, visual continuity and performance remain unverified until validation.
