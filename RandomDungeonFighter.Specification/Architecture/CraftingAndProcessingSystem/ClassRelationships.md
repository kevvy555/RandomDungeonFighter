# Crafting and Processing System - Class Relationships

```mermaid
classDiagram
    class Stage1ProcessingService {
        +Stage1ProcessResult Process(Stage1ProcessRequest, IDefinitionStore)
        +Stage1ValidationResult ValidateRequest(Stage1ProcessRequest, IDefinitionStore)
        +ProcessingMetrics? PredictOutcome(Stage1ProcessRequest, IDefinitionStore)
    }
    class IStage1ProcessingService {
        <<interface>>
        +Process(Stage1ProcessRequest, IDefinitionStore)
        +ValidateRequest(Stage1ProcessRequest, IDefinitionStore)
        +PredictOutcome(Stage1ProcessRequest, IDefinitionStore)
    }
    class Stage1ProcessRequest {
        +List<MaterialInstance> Inputs
        +bool CombineOutputs
        +Guid? RecipeId
        +double? MagicAugmentationAmount
        +double? HeatSetting
        +double? ForceSetting
    }
    class Stage1ProcessResult {
        +ProcessOutcome Outcome
        +List<MaterialInstance> Outputs
        +List<string> WarningMessages
    }
    class ProcessingRecipeDef {
        +ProcessType ProcessType
        +HeatWindowDef HeatWindow
        +MagicAugmentationParams MagicParams
        +ProcessingOutputDef Output
    }
    class ProcessingStationDef {
        +bool SupportsProcessType(ProcessType)
    }
    IStage1ProcessingService <|.. Stage1ProcessingService
    Stage1ProcessingService o-- ProcessingRecipeDef : uses
    Stage1ProcessingService o-- ProcessingStationDef : uses
    Stage1ProcessingService o-- Stage1ProcessRequest : consumes
    Stage1ProcessingService o-- Stage1ProcessResult : produces
    Stage1ProcessRequest o-- MaterialInstance : inputs
    Stage1ProcessResult o-- MaterialInstance : outputs
``