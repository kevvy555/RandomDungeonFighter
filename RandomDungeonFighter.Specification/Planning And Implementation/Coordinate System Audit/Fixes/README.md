# Coordinate System Fixes

This folder contains implementation-ready follow-up documents for the issues found in the coordinate-system audit.

## Recommended order

1. `F1-Coordinate-Space-Contracts.md`
2. `F2-Entity-Spatial-Normalization.md`
3. `F3-Rendering-And-Multiplayer-Alignment.md`

## What each fix covers

- `F1-Coordinate-Space-Contracts.md`
  - defines the sanctioned coordinate spaces and type ownership rules,
  - removes the root cause of type overloading,
  - sets migration rules for new code.

- `F2-Entity-Spatial-Normalization.md`
  - normalizes monsters, corpses, resource chunks, and floor objects,
  - upgrades persistence and runtime conversion boundaries,
  - eliminates the current Origin-hack and absolute-in-local patterns.

- `F3-Rendering-And-Multiplayer-Alignment.md`
  - unifies screen projection,
  - removes duplicated segment-offset math,
  - fixes remote-player segment rendering and related legacy paths.