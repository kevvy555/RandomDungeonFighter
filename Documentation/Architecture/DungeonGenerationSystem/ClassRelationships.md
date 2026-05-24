# Dungeon Generation System - Class Relationships

```mermaid
classDiagram
    class Segment {
        +SegmentAddress Address
        +SegmentState State
        +int DerivedSeed
        +ISegmentContent? Content
        +bool IsModified
    }
    class SegmentGenerationContext {
        +Segment Segment
        +BorderConstraints? Borders
        +Region Region
        +IReadOnlyList<Region> RegionStack
        +bool[,]? TileMask
        +SegmentTileBuffer Buffer
    }
    class ISegmentContentProvider {
        <<interface>>
        +SegmentTileKind BaseTileKind
        +ISegmentContent Generate(SegmentGenerationContext context)
    }
    class SegmentContent {
        +DensityMap Map
        +TileMap TileMap
        +TileLayer TileLayer
        +SegmentWorld World
        +DensityMap[] LevelMaps
        +TileMap[] LevelTileMaps
        +bool[] GeneratedLayers
        +int TotalLayers
        +int[][] ExposedLayerDepth
        +int[] LayerTileVariants
        +bool[] LayerHasMap
    }
    class TileMap {
        +int Width
        +int Height
        +TileType[][] Tiles
        +HashSet<(int X, int Y)> Doors
        +bool IsWall(int x, int y)
    }
    Segment "1" o-- "1" SegmentGenerationContext : generation
    SegmentGenerationContext "1" o-- "1" SegmentTileBuffer : buffer
    ISegmentContentProvider <|.. SegmentContent : produces
    Segment "1" o-- "0..1" ISegmentContent : content
    SegmentContent "1" o-- "1" TileMap : uses
    SegmentContent "1" o-- "1" TileLayer : uses
    SegmentContent "1" o-- "1" SegmentWorld : uses
    SegmentContent "1" o-- "*" DensityMap : has
    SegmentContent "1" o-- "*" TileMap : has
``