# World Generation System Data Flow Diagram

```mermaid
flowchart TD
    subgraph World Generation
        SM[SpatialManager]
        REG[Region]
        SEG[Segment]
        SCP[ISegmentContentProvider]
        SGC[SegmentGenerationContext]
        SC[SegmentContent]
        STB[SegmentTileBuffer]
    end

    GameLogic -- "Request Segment" --> SM
    SM -- "Find/Create Segment" --> SEG
    SM -- "Find Region" --> REG
    SM -- "Select Provider" --> SCP
    SM -- "Create Context" --> SGC
    SCP -- "Generate Content" --> SC
    SGC -- "Tile Buffer" --> STB
    SC -- "Assign to Segment" --> SEG
    SEG -- "Return to GameLogic" --> GameLogic
```
