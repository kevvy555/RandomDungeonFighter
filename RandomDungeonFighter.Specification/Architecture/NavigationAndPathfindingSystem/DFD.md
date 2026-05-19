# Navigation and Pathfinding System - Data Flow Diagram

```mermaid
flowchart TD
    Agent[Monster or AI Agent] -->|path request| AStarPathfinder
    AStarPathfinder -->|tile checks| VoxelGeometryState
    Blockers[Door/Corpse blockers callback] --> AStarPathfinder
    VoxelGeometryState --> AStarPathfinder
    AStarPathfinder -->|waypoint list| Agent
    Agent -->|follow path| MovementSystem[Movement Update]
``