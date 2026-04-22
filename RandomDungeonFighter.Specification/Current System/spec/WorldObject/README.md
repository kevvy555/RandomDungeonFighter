# WorldObject

Physical things that exist in the world. Base concept maps to `WorldObjectBase` in code (spatial position, rotation, scale, collision).

## Hierarchy

- **Item** — constructed objects (weapons, tools, armour)
  - Item Structure — parts, connections, anchors, item graph
  - Dropped Items — items in the world (pickup, destruction)
- **Material** — raw and processed substances
  - Material Properties — 8 base physical properties, categories, rarity
  - Magic — magic-specific material properties (affinity, conductivity, essence)

## Cross-References

- [Actor/Inventory](../Actor/Inventory/Inventory.md) — actors carry and equip world objects
- [Process/Crafting](../Process/Crafting/Crafting.md) — items are built through crafting
- [Process/Processing](../Process/Processing/Processing.md) — materials are transformed through processing
