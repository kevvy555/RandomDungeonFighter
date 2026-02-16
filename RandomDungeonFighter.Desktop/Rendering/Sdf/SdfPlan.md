# SDF Plan (Jump Flood) for RandomDungeonFighter.Desktop

Target: very large maps (up to 2048x2048 tiles) with SDF resolution ~= 4 pixels per tile.

## Key constraints
- 2048*4 = 8192 => SDF textures can be 8192x8192.
- 8192x8192 RGBA32 is ~256MB per RT. Two ping-pong RTs + extras can exceed VRAM.

## Practical approach
- Use a camera-centered **windowed SDF** (streaming): generate SDF only for the visible region + margin.
  - Region in tiles: viewTiles + padding.
  - Region in pixels: regionTiles * pixelsPerTile.

## Pipeline outline
1. Build a tile mask for the visible region (solid/empty) into a small RT.
2. Seed RT: store nearest boundary point coordinates (or large sentinel). Encode coords in RG16F/RG32 or RGBA8 packing.
3. Run JFA passes: step sizes: 2^k down to 1.
4. Final shade: compute signed distance in pixels, map to wall/floor/edge.

## Notes
- Full-map SDF at 8192^2 likely requires careful formats (R16F/RG16F) and/or chunking.
- Streaming/windowed SDF keeps memory bounded and works well with a scrolling camera.
