# World Generation System Sequence Diagram

```mermaid
sequenceDiagram
    participant GameLogic
    participant SpatialManager
    participant Region
    participant ISegmentContentProvider
    participant SegmentGenerationContext
    participant Segment
    participant SegmentContent

    GameLogic->>SpatialManager: RequestSegment(address)
    SpatialManager->>SpatialManager: Find/Create Segment
    SpatialManager->>Region: FindOwningRegion(address)
    SpatialManager->>ISegmentContentProvider: SelectProvider(region)
    SpatialManager->>SegmentGenerationContext: CreateContext(segment, region, ...)
    ISegmentContentProvider->>SegmentContent: Generate(context)
    SegmentContent-->>Segment: AssignContent
    SpatialManager-->>GameLogic: Return Segment
```
