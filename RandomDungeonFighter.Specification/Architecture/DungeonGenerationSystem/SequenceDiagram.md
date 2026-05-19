# Dungeon Generation System - Sequence Diagram

```mermaid
sequenceDiagram
    participant Player
    participant Region
    participant Segment
    participant Provider as ISegmentContentProvider
    participant Context as SegmentGenerationContext
    participant Content as SegmentContent

    Player->>Region: Enter region
    Region->>Segment: Request segment
    Segment->>Provider: Request content
    Provider->>Context: Build generation context
    Provider->>Content: Generate content
    Content->>Segment: Assign content
``