# Deferred work

GLB/finished art, realistic textures and terrain, advanced shaders/VFX, sophisticated skeleton pipeline, advanced visual optimisation, unrelated gameplay redesign, unrelated legacy refactoring. Basic performance guardrails (bounded streaming, combined meshes, lifecycle) remain mandatory. Any legacy-only feature retirement requires approval; no new features implied. Record discovered unrelated debt and follow-up issues here.

## User clarification 2026-11-30
Legacy save migration is removed from scope (D17) because there are no existing saves. This is not a waiver of functional save/resume, persistence, new-save round-trip tests or protection against silent overwrite. No data deletion authorised.
