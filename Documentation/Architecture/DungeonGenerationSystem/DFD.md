# Dungeon Generation System - Data Flow Diagram

```mermaid
flowchart TD
    Player["Player Action"] -->|"Enter Region"| Region
    Region -->|"Request Segment"| Segment
    Segment -->|"Needs Content"| ISegmentContentProvider
    ISegmentContentProvider -->|"Generate"| SegmentGenerationContext
    SegmentGenerationContext -->|"Provides Context"| ISegmentContentProvider
    ISegmentContentProvider -->|"Produces"| SegmentContent
    SegmentContent -->|"Assigned To"| Segment
    SegmentContent -->|"TileMap, TileLayer, World"| TileMap
    SegmentContent -->|"TileMap, TileLayer, World"| TileLayer
    SegmentContent -->|"TileMap, TileLayer, World"| SegmentWorld
    SegmentContent -->|"Level Data"| DensityMap
``