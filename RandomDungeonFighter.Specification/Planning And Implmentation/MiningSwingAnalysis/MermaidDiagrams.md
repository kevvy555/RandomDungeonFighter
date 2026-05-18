# Mining Swing System - Mermaid Diagrams

## 1. Class Relationships (Enhanced)

```mermaid
graph TD
    subgraph Input["Input & Routing"]
        DIC["DungeonInteractionController"]
    end
    
    subgraph GraphicsLayer["GraphicsEngine - Presentation Layer"]
        MSH["MiningSwingHandler"]
        UMS["UndergroundMiningSwingSession"]
        GripSvc["GripAssessmentService"]
        CharSvc["CharacterService"]
        FloatText["FloatingTextManager"]
        Sound["SoundService"]
    end
    
    subgraph CoreInterface["Core Interface"]
        IMO["IMiningSwingOrchestrator"]
    end
    
    subgraph CoreLayer["CoreGameEngine - Game Logic Layer"]
        MiningOrch["MiningSwingOrchestrator"]
        MiningDmg["MiningDamageService"]
        MiningYield["MiningYieldService"]
        SessionCtrl["GameSessionController"]
        WeaponImpact["WeaponImpactPipeline"]
    end
    
    subgraph CoreServices["Core Services"]
        Stamina["IStaminaService"]
        Effects["IEffectsEngine"]
        ContactSel["IWeaponContactSelector"]
        Derived["IDerivedStatsService"]
        Defs["IDefinitionStore"]
    end
    
    subgraph WorldState["World State"]
        Voxels["Voxel Grid"]
        Tiles["Surface Tiles"]
        Entities["Game Entities"]
    end
    
    DIC -->|routes| MSH
    MSH -->|holds| UMS
    MSH -->|uses| GripSvc
    MSH -->|uses| CharSvc
    MSH -->|calls| IMO
    MSH -->|uses| MiningDmg
    MSH -->|uses| MiningYield
    MSH -->|uses| FloatText
    MSH -->|uses| Sound
    MSH -->|calls| SessionCtrl
    
    IMO -->|implements| MiningOrch
    
    MiningOrch -->|uses| MiningDmg
    MiningOrch -->|uses| WeaponImpact
    MiningOrch -->|uses| Stamina
    MiningOrch -->|uses| Effects
    MiningOrch -->|uses| ContactSel
    MiningOrch -->|uses| Derived
    MiningOrch -->|uses| Defs
    
    SessionCtrl -->|manages| Voxels
    SessionCtrl -->|manages| Tiles
    SessionCtrl -->|manages| Entities
    
    MiningYield -->|creates| Entities
    WeaponImpact -->|affects| Entities
    
    style DIC fill:#90EE90
    style MSH fill:#FFB6C1
    style UMS fill:#DDA0DD
    style IMO fill:#FFB6C1
    style MiningOrch fill:#87CEEB
    style SessionCtrl fill:#87CEEB
    style GraphicsLayer fill:#fff9e6
    style CoreLayer fill:#e6f2ff
    style Input fill:#e6ffe6
```

## 2. Sequence Diagram - Surface Mining

```mermaid
sequenceDiagram
    participant User as User Input
    participant DIC as DungeonInteractionController
    participant MSH as MiningSwingHandler
    participant GAS as GripAssessmentService
    participant IMO as IMiningSwingOrchestrator
    participant MDS as MiningDamageService
    participant GSC as GameSessionController
    participant MYS as MiningYieldService
    
    User->>DIC: Left Click
    activate DIC
    DIC->>MSH: ProcessDigSwing(mouse, underground:false, hoverTile)
    deactivate DIC
    
    activate MSH
    MSH->>GAS: PrepareSwingContext()
    activate GAS
    GAS-->>MSH: SwingContext{weapon, character, stats}
    deactivate GAS
    
    MSH->>MSH: CollectMiningContacts()
    activate MSH
    Note over MSH: Cast weapon OBB<br/>Collect tile impacts
    MSH-->>MSH: MiningContactResolution
    deactivate MSH
    
    MSH->>IMO: ExecuteOrchestratedSwing(context, tileX, tileY, ...)
    activate IMO
    
    IMO->>IMO: Validate preconditions
    alt Precondition Check
        IMO->>IMO: Check weapon not broken
        IMO->>IMO: Check handling sufficient
        IMO->>IMO: Check stamina available
    end
    
    IMO->>IMO: Drain stamina with penalties
    IMO->>MDS: ComputeSwingDamage(weapon, wielder)
    activate MDS
    MDS-->>IMO: double damage
    deactivate MDS
    
    IMO->>IMO: Apply effects
    IMO->>IMO: Process weapon impact
    activate IMO
    Note over IMO: WeaponImpactPipeline<br/>applies stress to parts
    IMO-->>IMO: MiningSwingResult
    deactivate IMO
    
    IMO-->>MSH: MiningSwingResult
    deactivate IMO
    
    MSH->>MSH: ApplyDigDamageToContacts(contacts, damage)
    activate MSH
    
    loop For each contact tile
        MSH->>MDS: ComputeOreResistance(materialId)
        activate MDS
        MDS-->>MSH: double resistance
        deactivate MDS
        
        MSH->>GSC: TryDigSurfaceTile(x, y, weightedDamage, ...)
        activate GSC
        GSC-->>MSH: MineVoxelResult
        deactivate GSC
        
        MSH->>MYS: CreateChunkYield(result)
        activate MYS
        MYS-->>MSH: ResourceChunkEntity
        deactivate MYS
        
        MSH->>GSC: Spawn chunk entity
        activate GSC
        deactivate GSC
    end
    
    deactivate MSH
    
    MSH->>MSH: Show feedback (text, sound, animation)
    deactivate MSH
```

## 3. Sequence Diagram - Underground Mining

```mermaid
sequenceDiagram
    participant User as User Input
    participant DIC as DungeonInteractionController
    participant MSH as MiningSwingHandler
    participant UMS as UndergroundMiningSwingSession
    participant Scene as DungeonGameScene
    participant IMO as IMiningSwingOrchestrator
    
    User->>DIC: Left Click (underground mode)
    activate DIC
    DIC->>MSH: ProcessDigSwing(mouse, underground:true)
    deactivate DIC
    
    activate MSH
    MSH->>MSH: PrepareSwingContext()
    MSH->>MSH: StartUndergroundMiningSwing()
    
    Note over MSH: Create UndergroundMiningSwingSession
    MSH->>UMS: new() {Phase: Striking, ...}
    activate UMS
    
    MSH->>MSH: Activate animation
    MSH->>MSH: Emit SwingStart callback
    
    deactivate MSH
    
    Note over Scene: Per-frame update loop
    loop Every frame while swing active
        Scene->>MSH: TickUndergroundMiningSwing()
        activate MSH
        
        MSH->>MSH: Check limbRenderer.IsActionSwingActive
        alt Still animating?
            MSH->>MSH: Get normalized animation time
            MSH->>MSH: SampleUndergroundWeaponContacts()
            activate MSH
            Note over MSH: Cast weapon OBB<br/>Sample contacts
            MSH-->>MSH: MiningContactResolution
            deactivate MSH
            
            alt Contacts found?
                Note over MSH: First contact detected!
                MSH->>UMS: Phase = Recovering
                MSH->>MSH: Interrupt animation
                
                MSH->>IMO: ExecuteOrchestratedSwing(...)
                activate IMO
                Note over IMO: Full swing pipeline<br/>(validate, drain, damage, stress)
                IMO-->>MSH: MiningSwingResult
                deactivate IMO
                
                MSH->>MSH: ApplyDigDamageToContacts()
                MSH->>MSH: Show feedback
                
                MSH->>UMS: DamageResolved = true
            else No contacts yet
                Note over MSH: Continue sampling
            end
        else Animation finished
            MSH->>UMS: null (end session)
            Note over MSH: Session cleared
        end
        
        deactivate MSH
    end
    
    deactivate UMS
```

## 4. State Machine - Underground Swing Phases

```mermaid
stateDiagram-v2
    [*] --> Idle
    
    Idle -->|ProcessDigSwing<br/>click detected| Initializing
    
    Initializing -->|PrepareSwingContext<br/>StartUndergroundMiningSwing| Striking
    
    Striking -->|TickUndergroundMiningSwing<br/>No contacts yet| Striking: Monitor animation
    
    Striking -->|Contact detected!<br/>SampleUndergroundWeaponContacts| Resolving
    
    Resolving -->|ExecuteOrchestratedSwing<br/>Apply damage| Recovering
    
    Recovering -->|TickUndergroundMiningSwing<br/>Animation ends| Idle
    
    Striking -->|Animation interrupted<br/>or ended without hit| Idle
    
    Idle -->|ProcessDigSwing<br/>next click| Initializing
    
    note right of Idle
        No active swing
        Ready for input
    end note
    
    note right of Initializing
        Create session
        Activate animation
    end note
    
    note right of Striking
        Per-frame contact sampling
        Waiting for weapon hit
    end note
    
    note right of Resolving
        Orchestrate damage
        Apply to voxels
        Create yields
    end note
    
    note right of Recovering
        Weapon impact resolved
        Animation continuing
        No further damage
    end note
```

## 5. Data Flow Diagram - Complete Pipeline

```mermaid
graph TD
    A["[1] Mouse Input<br/>Left Click"] -->|ProcessMouseInteractions| B["[2] DungeonInteractionController<br/>Route by mode"]
    
    B -->|Underground: true| C["[3a] StartUndergroundMiningSwing<br/>Create session & animate"]
    B -->|Underground: false| D["[3b] CollectMiningContacts<br/>Single OBB cast"]
    
    C -->|per-frame| E["[4] TickUndergroundMiningSwing<br/>Sample OBB contacts"]
    E -->|Hit detected| F["[5] SampleUndergroundWeaponContacts<br/>Get impact points"]
    D -->|Contacts found| F
    
    F -->|Contact data| G["[6] ExecuteOrchestratedSwing<br/>CoreGameEngine"]
    
    G -->|Validate| H["[6.1] Check Preconditions<br/>Weapon OK? Handling OK? Stamina OK?"]
    H -->|FAIL| I["Block: Show Reason"]
    H -->|PASS| J["[6.2] Drain Stamina<br/>Base × Complexity × Handling × Encumbrance"]
    
    J -->|Weapon data| K["[6.3] Compute Damage<br/>MiningDamageService"]
    K -->|Raw damage| L["[6.4] Apply Effects<br/>OnImpact triggers"]
    L -->|Effective damage| M["[6.5] Weapon Impact<br/>WeaponImpactPipeline"]
    M -->|Result| N["[6.6] Return MiningSwingResult"]
    
    N -->|Back to Graphics| O["[7] ApplyDigDamageToContacts<br/>Distribute damage by weight"]
    
    O -->|For each contact| P["[8] Resolve Ore Resistance<br/>Material properties"]
    P -->|Weighted damage| Q["[9] TryDigVoxelAt/Surface<br/>GameSessionController"]
    Q -->|MineVoxelResult| R["[10] CreateChunkYield<br/>MiningYieldService"]
    R -->|Entity| S["[11] Spawn entity<br/>Update world"]
    
    S -->|Success| T["[12] Show Feedback<br/>Text + Sound + VFX"]
    I -->|No damage| T
    
    T -->|Animation| U["[13] Render Frame<br/>Display all updates"]
    
    style A fill:#FFE4B5
    style B fill:#90EE90
    style C fill:#DDA0DD
    style D fill:#DDA0DD
    style E fill:#DDA0DD
    style F fill:#DDA0DD
    style G fill:#87CEEB
    style H fill:#87CEEB
    style J fill:#87CEEB
    style K fill:#87CEEB
    style L fill:#87CEEB
    style M fill:#87CEEB
    style N fill:#87CEEB
    style O fill:#FFB6C1
    style P fill:#FFB6C1
    style Q fill:#FFB6C1
    style R fill:#FFB6C1
    style S fill:#FFB6C1
    style T fill:#FFE4B5
    style U fill:#FFE4B5
    style I fill:#FF6B6B
```

## 6. Component Architecture Diagram

```mermaid
graph TB
    subgraph Input["INPUT LAYER"]
        Mouse["Mouse Input"]
    end
    
    subgraph GraphicsController["GRAPHICS ENGINE - CONTROLLERS"]
        DIC["DungeonInteractionController"]
        MSH["MiningSwingHandler"]
    end
    
    subgraph GraphicsState["GRAPHICS ENGINE - STATE"]
        UMS["UndergroundMiningSwingSession"]
        SwingAnim["SwingAnimState"]
        DroppedParts["List<DroppedPart>"]
    end
    
    subgraph GraphicsFeedback["GRAPHICS ENGINE - FEEDBACK"]
        FloatText["FloatingTextManager"]
        Sound["SoundService"]
        ItemRenderer["ItemRenderer"]
    end
    
    subgraph GraphicsServices["GRAPHICS ENGINE - SERVICES"]
        GripSvc["GripAssessmentService"]
        CharSvc["CharacterService"]
    end
    
    subgraph CoreInterface["CORE INTERFACE LAYER"]
        IMO["IMiningSwingOrchestrator"]
    end
    
    subgraph CoreOrchestration["CORE ENGINE - ORCHESTRATION"]
        MiningOrch["MiningSwingOrchestrator"]
    end
    
    subgraph CoreServices["CORE ENGINE - SERVICES"]
        MiningDmg["MiningDamageService"]
        MiningYield["MiningYieldService"]
        Stamina["IStaminaService"]
        Effects["IEffectsEngine"]
        Derived["IDerivedStatsService"]
        ContactSel["IWeaponContactSelector"]
    end
    
    subgraph CorePipeline["CORE ENGINE - PIPELINE"]
        WeaponImpact["WeaponImpactPipeline"]
    end
    
    subgraph DataLayer["DATA ACCESS LAYER"]
        Defs["IDefinitionStore"]
        SessionCtrl["GameSessionController"]
    end
    
    subgraph WorldState["WORLD STATE"]
        Voxels["Voxel Grid"]
        Tiles["Surface Tiles"]
        Entities["Game Entities"]
    end
    
    Mouse -->|click| DIC
    DIC -->|route| MSH
    
    MSH -->|manage| UMS
    MSH -->|use| SwingAnim
    MSH -->|populate| DroppedParts
    
    MSH -->|show| FloatText
    MSH -->|play| Sound
    MSH -->|render| ItemRenderer
    
    MSH -->|query| GripSvc
    MSH -->|get state| CharSvc
    
    MSH -->|call| IMO
    MSH -->|compute| MiningDmg
    MSH -->|create| MiningYield
    
    IMO -->|implement| MiningOrch
    
    MiningOrch -->|use| MiningDmg
    MiningOrch -->|drain| Stamina
    MiningOrch -->|apply| Effects
    MiningOrch -->|compute| Derived
    MiningOrch -->|select| ContactSel
    MiningOrch -->|apply| WeaponImpact
    
    MiningOrch -->|lookup| Defs
    MSH -->|lookup| Defs
    
    MSH -->|query/update| SessionCtrl
    
    SessionCtrl -->|read/write| Voxels
    SessionCtrl -->|read/write| Tiles
    SessionCtrl -->|manage| Entities
    
    MiningYield -->|create| Entities
    WeaponImpact -->|affect| Entities
    
    style Input fill:#FFE4B5
    style GraphicsController fill:#FFB6C1
    style GraphicsState fill:#DDA0DD
    style GraphicsFeedback fill:#FFE4B5
    style GraphicsServices fill:#FFB6C1
    style CoreInterface fill:#B0E0E6
    style CoreOrchestration fill:#87CEEB
    style CoreServices fill:#87CEEB
    style CorePipeline fill:#87CEEB
    style DataLayer fill:#E0E0E0
    style WorldState fill:#98FB98
```

## 7. Damage Calculation Flow

```mermaid
graph TD
    A["Weapon Instance<br/>& Wielder Stats"] -->|Input| B["Compute Base Damage"]
    A -->|Input| B
    
    B -->|weapon.DamageValue<br/>wielder.Strength| C["Apply Contact Part<br/>Finishing vs Structural"]
    
    C -->|ContactPartTransfer| D["Apply Multipliers"]
    
    D -->|wielder.InjuryStrengthMultiplier<br/>wielder.BloodStrengthMultiplier| E["Raw Damage"]
    
    E -->|Input| F["Effects Engine<br/>OnImpact Trigger"]
    
    F -->|DamageModifier| G["Effective Damage"]
    
    G -->|Input| H["Material Resistance<br/>Ore Hardness"]
    
    H -->|TargetHardness| I["Weapon Stress<br/>WeaponImpactPipeline"]
    
    I -->|Stress Factor| J["Check Part Breakage<br/>Update Durability"]
    
    J -->|Successful Hit| K["Apply to Tiles<br/>Create Yields"]
    J -->|Failed Hit| L["No Damage"]
    
    style A fill:#FFB6C1
    style B fill:#87CEEB
    style C fill:#87CEEB
    style D fill:#87CEEB
    style E fill:#87CEEB
    style F fill:#87CEEB
    style G fill:#87CEEB
    style H fill:#87CEEB
    style I fill:#87CEEB
    style J fill:#87CEEB
    style K fill:#FFB6C1
    style L fill:#FF6B6B
```

## 8. Stamina Cost Calculation

```mermaid
graph TD
    A["BaseStaminaCostPerSwing<br/>1.1 sec equivalent"] -->|Base| B["Complexity Penalty"]
    
    C["ComplexityScore<br/>weapon stat"] -->|Input| B
    D["ComplexityMultiplierScale<br/>tuning"] -->|Input| B
    
    B -->|1.0 + Score × Scale| E["Handling Penalty"]
    
    F["Wielder.Strength"] -->|Input| E
    G["Weapon.HandlingDemand"] -->|Input| E
    
    E -->|1.0 / max(Cap, ratio)| H["Encumbrance Penalty"]
    
    I["Encumbrance Ratio<br/>from inventory"] -->|Input| H
    J["EncumbranceCostScale<br/>tuning"] -->|Input| H
    
    H -->|1.0 + Ratio × Scale| K["Drain Zone Multiplier"]
    
    L["Stamina.GetDrainMultiplier<br/>current zone"] -->|Input| K
    
    K -->|Final × Zone| M["Final Stamina Cost"]
    
    N["Clamped to<br/>MinStaminaCostPerSwing"] -->|Input| M
    
    M -->|Apply| O["Wielder.StaminaCurrent--"]
    
    style A fill:#87CEEB
    style B fill:#87CEEB
    style E fill:#87CEEB
    style H fill:#87CEEB
    style K fill:#87CEEB
    style M fill:#FFB6C1
    style O fill:#FFB6C1
    style C fill:#B0E0E6
    style D fill:#B0E0E6
    style F fill:#B0E0E6
    style G fill:#B0E0E6
    style I fill:#B0E0E6
    style J fill:#B0E0E6
    style L fill:#B0E0E6
    style N fill:#B0E0E6
```

## 9. Ore Resistance & Yield Calculation

```mermaid
graph TD
    A["Material Definition<br/>Physical Properties"] -->|Input| B["Ore Resistance"]
    
    C["Density"] -->|Input| B
    D["StructuralStrength"] -->|Input| B
    E["Durability"] -->|Input| B
    
    B -->|voxelMassKg × structFactor × durFactor<br/>× OreResistanceScale| F["Resistance Value"]
    
    F -->|Used by| G["Weapon Stress<br/>Higher resistance<br/>= More stress"]
    
    G -->|Threshold check| H{"Part<br/>Breaks?"}
    
    H -->|Yes| I["Part Detached<br/>Durability degraded"]
    H -->|No| J["Normal hit"]
    
    A -->|Input| K["Yield Calculation"]
    
    L["Position Hash<br/>Deterministic"] -->|Input| K
    M["MinYield=0.01<br/>MaxYield=1.0"] -->|Input| K
    N["MinPurity=0.3<br/>MaxPurity=1.0"] -->|Input| K
    
    K -->|Computed| O["Purity & Yield<br/>Factor"]
    
    O -->|Applied to| P["ResourceChunkEntity<br/>Dimensions & Mass"]
    
    P -->|Spawned at| Q["Impact Point<br/>in World"]
    
    style A fill:#B0E0E6
    style B fill:#87CEEB
    style F fill:#87CEEB
    style G fill:#87CEEB
    style H fill:#FFE4B5
    style I fill:#FFB6C1
    style J fill:#FFB6C1
    style K fill:#87CEEB
    style O fill:#87CEEB
    style P fill:#FFB6C1
    style Q fill:#FFB6C1
    style C fill:#B0E0E6
    style D fill:#B0E0E6
    style E fill:#B0E0E6
    style L fill:#B0E0E6
    style M fill:#B0E0E6
    style N fill:#B0E0E6
```

## 10. Error Handling & Block Reasons

```mermaid
graph TD
    A["Precondition Check<br/>In MiningSwingOrchestrator"] -->|Check 1| B{"Weapon<br/>Broken?"}
    
    B -->|YES| C["SwingBlockReason.WeaponBroken"]
    B -->|NO| D{"Handling<br/>Sufficient?"}
    
    D -->|Strength / HandlingDemand<br/>< Minimum| E["SwingBlockReason.HandlingTooLow"]
    D -->|Ratio OK| F{"Stamina<br/>Available?"}
    
    F -->|After all penalties<br/>Cost > Current| G["SwingBlockReason.InsufficientStamina"]
    F -->|Enough Stamina| H["SwingBlockReason.None<br/>PROCEED"]
    
    C -->|Return| I["MiningSwingResult<br/>Succeeded: false"]
    E -->|Return| I
    G -->|Return| I
    H -->|Execute swing| J["MiningSwingResult<br/>Succeeded: true"]
    
    I -->|Back to Handler| K["Show Block Message<br/>UI Feedback"]
    J -->|Back to Handler| L["Apply damage<br/>Create yields"]
    
    K -->|No damage| M["End swing"]
    L -->|Success| M
    
    style A fill:#87CEEB
    style B fill:#FFE4B5
    style D fill:#FFE4B5
    style F fill:#FFE4B5
    style C fill:#FF6B6B
    style E fill:#FF6B6B
    style G fill:#FF6B6B
    style H fill:#90EE90
    style I fill:#FF6B6B
    style J fill:#90EE90
    style K fill:#FFE4B5
    style L fill:#90EE90
    style M fill:#FFE4B5
```

## 11. Contact Detection Methods

```mermaid
graph TD
    subgraph Underground["UNDERGROUND MODE<br/>Per-Frame OBB Sampling"]
        A["Get Limb Pose<br/>from Animation"]
        B["Compute Weapon OBB<br/>at current frame"]
        C["Cast OBB vs Voxel Grid"]
        D["Collect All Contacts<br/>Store in List"]
        E["Return on First Hit"]
        
        A --> B
        B --> C
        C --> D
        D --> E
    end
    
    subgraph Surface["SURFACE MODE<br/>Single-Frame OBB Cast"]
        F["Get Player Position<br/>& Facing Angle"]
        G["Compute Weapon OBB<br/>from grip position"]
        H["Cast OBB vs Surface Grid"]
        I["Collect Contacts<br/>from target tile area"]
        J["Return Immediately"]
        
        F --> G
        G --> H
        H --> I
        I --> J
    end
    
    subgraph Result["Contact Resolution<br/>Both Modes"]
        K["MiningContactResolution"]
        L["List<MiningTileContact>"]
        M["Selected Contact Part ID"]
        N["Grip World Position"]
        O["Impact Along Facing"]
        
        K --> L
        K --> M
        K --> N
        K --> O
    end
    
    Underground --> Result
    Surface --> Result
    
    Result -->|Distributed to| P["ApplyDigDamageToContacts<br/>Weighted damage per tile"]
    
    style Underground fill:#DDA0DD
    style Surface fill:#DDA0DD
    style Result fill:#FFB6C1
    style A fill:#FFE4B5
    style B fill:#87CEEB
    style C fill:#87CEEB
    style D fill:#FFB6C1
    style E fill:#FFB6C1
    style F fill:#FFE4B5
    style G fill:#87CEEB
    style H fill:#87CEEB
    style I fill:#FFB6C1
    style J fill:#FFB6C1
    style P fill:#90EE90
```

## 12. Weapon Impact Pipeline

```mermaid
graph TD
    A["WeaponImpactRequest<br/>Weapon + Target Hardness"] -->|Input| B["Apply Impact"]
    
    B -->|For each part| C{"Stress ≥<br/>Threshold?"}
    
    C -->|NO| D["Update durability"]
    C -->|YES| E["Mark part broken<br/>Queue detachment"]
    
    D -->|Continue| F["Check instability<br/>Cascade events"]
    E -->|Update durability| F
    
    F -->|High instability?| G{"Cascade<br/>Fail?"}
    
    G -->|YES| H["Trigger cascade<br/>detach parts"]
    G -->|NO| I["Normal failure state"]
    
    H -->|Update| J["Collect Detached Parts<br/>Generate Events"]
    I -->|Update| J
    
    J -->|Return| K["WeaponImpactResult<br/>Updated Weapon"]
    
    K -->|Contains| L["List<EntityId> DetachedParts"]
    K -->|Contains| M["List<IGameEvent> Events"]
    K -->|Contains| N["ItemLifecycleState"]
    
    style A fill:#FFB6C1
    style B fill:#87CEEB
    style C fill:#FFE4B5
    style D fill:#87CEEB
    style E fill:#87CEEB
    style F fill:#87CEEB
    style G fill:#FFE4B5
    style H fill:#FF6B6B
    style I fill:#87CEEB
    style J fill:#87CEEB
    style K fill:#87CEEB
    style L fill:#FFB6C1
    style M fill:#FFB6C1
    style N fill:#FFB6C1
```
