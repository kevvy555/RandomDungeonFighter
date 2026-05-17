# Per-Hand Weapon Hold Tilt

- Scope: runtime-only per-hand weapon hold tilt, no save/load in this task.
- Ownership: creature-side state keyed by hand side index.
- Input: direction-based rotate-left and rotate-right controls.
- Mutation target: dominant participating hand only.
- Visual model:
  - existing arm-pitch foreshortening continues to scale weapon length/height
  - new hand-held tilt adds a separate width projection so the weapon can appear to point down into the scene
- Collision model: weapon OBBs must mirror both projections so debug overlay and wall collision match rendering.
- Shared path: player input drives the player value now, but monsters and NPCs should consume the same state shape with zero tilt by default.
