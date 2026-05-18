# Rendering System Data Flow Diagram

```mermaid
flowchart TD
    subgraph GameLoop
        Update["Game Update<br/>AnimationResolver.UpdateLayers"]
        Input["Input Handling<br/>Camera, Zoom"]
    end

    subgraph RenderingPipeline
        DRC[DungeonRenderCoordinator]
        MR[MonsterRenderer]
        CLR[CreatureLimbRenderer]
        SR[SpaceRenderer]
        FTM[FloatingTextManager]
        SLM[SeveredLimbManager]
    end

    subgraph StrategyPattern
        ILDS["ILimbDrawStrategy<br/>(Interface)"]
        TLS["TextureLimbDrawStrategy<br/>(Textured)"]
        DLS["DebugLimbDrawStrategy<br/>(Debug)"]
    end

    subgraph AssetGeneration
        CBL[CreatureBodyLayout]
        LLE[LimbLayoutEntry]
        IR[ItemRenderer]
        WLR[WoundLineRenderer]
        PSM[ProceduralSplatMaskFactory]
    end

    subgraph Output
        SB["SpriteBatch<br/>MonoGame Graphics"]
        Screen["Screen Output"]
    end

    Update --> DRC
    Input --> DRC
    DRC --> MR
    DRC --> SR
    DRC --> FTM
    DRC --> SLM
    MR --> CLR
    CLR --> CBL
    CLR --> ILDS
    CBL --> LLE
    ILDS <--> TLS
    ILDS <--> DLS
    TLS --> IR
    CLR --> WLR
    WLR --> PSM
    MR --> IR
    DRC --> SB
    SR --> SB
    FTM --> SB
    SLM --> SB
    SB --> Screen
```
