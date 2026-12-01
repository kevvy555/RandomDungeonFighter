# Batched implementation checkpoint — #93 / #96
User requested code first and consolidated testing. This commit is staged with the preceding combat integration before publishing the branch once.

#93: Candidate anatomical foot placement now stages independent copies of native pose and contact cache. If ordinary solution cannot retain all desired planted feet, try smallest bounded up/down pelvis shifts up to 8% of rest height (maximum 0.12m). Reuse exact existing two-link solver and per-part conservative terrain clearance; only an improvement is committed. Legacy path unchanged. Added copy and terrain clearance regressions. Remaining: realistic uneven/stair stance and actual pelvis recovery test matrix, performance and visual acceptance. No change to canonical actor position. 

#96: Initial severance now attempts bounded whole-branch clearance against terrain, doors and corpse stacks, with nearest clear visible anchor within 0.75 tile. Preserve existing identity and inventory semantics; if no clear anchor, retain the unique object at the original hit and report explicit feedback. No falling/ragdoll. Tests cover near-wall recovery and impossible placement. Remaining: runtime pickup/recovery validation and radial surface lying orientation. 

Architecture: Core only. No new oversized methods, no duplicate gameplay state, no save schema changes. Shared geometry and solver reused. No production scale activated; actual production composition and calibrated corpse stacking remain outstanding. Final consolidated CI pending.
