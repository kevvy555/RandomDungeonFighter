# World Generation System Class Relationships

```mermaid
classDiagram
    class SpatialManager {
        -Dictionary~SegmentAddress, Segment~ _segments
        -Dictionary~RegionType, ISegmentContentProvider~ _providers
        -List~Region~ _rootRegions
        +AddRootRegion(region)
        +RootRegions
        +MaxGeneratedSegments
        +SegmentSizeTiles
        +MasterSeed
        +Events
    }
    class Region {
        +Guid Id
        +string Name
        +RegionType Type
        +RegionBounds Bounds
        +IRegionShape Shape
        +int DerivedSeed
        +Region? Parent
        +List~Region~ Children
        +Dictionary~string, object~ Metadata
    }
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
        +IReadOnlyList~Region~ RegionStack
        +bool[,]? TileMask
        +SegmentTileBuffer Buffer
    }
    class ISegmentContentProvider {
        +SegmentTileKind BaseTileKind
        +ISegmentContent Generate(context)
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
    class SegmentWorld
    class SegmentTileBuffer {
        +int Size
        +SegmentTileKind[,] Tiles
        +Paint(kind, mask)
    }

    SpatialManager "1" o-- "*" Region
    SpatialManager "1" o-- "*" Segment
    SpatialManager "1" o-- "*" ISegmentContentProvider
    Region "1" o-- "*" Region : Children
    Region "1" o-- "0..1" Region : Parent
    Segment "1" o-- "0..1" SegmentContent
    SegmentGenerationContext "1" o-- "1" Segment
    SegmentGenerationContext "1" o-- "1" Region
    SegmentGenerationContext "1" o-- "1" SegmentTileBuffer
    ISegmentContentProvider <|.. SegmentContent
    SegmentContent "1" o-- "1" SegmentWorld
    SegmentContent "1" o-- "*" DensityMap
    SegmentContent "1" o-- "*" TileMap
    SegmentTileBuffer "1" o-- "*" Segment
```
