# Persistence System Data Flow Diagram

```mermaid
flowchart TD
    subgraph Persistence System
        SGS[SaveGameSerializer]
        DSC[DesktopStorageClient]
        LCS[LocalCharacterStore]
        LGS[LocalGameSettingsStore]
        LIS[LocalItemStore]
        JCR[JsonFileCharactersRepository]
        JGSR[JsonFileGameSettingsRepository]
    end

    subgraph Storage
        CharFiles["Character Files<br/>JSON"]
        SettingFiles["Settings Files<br/>JSON"]
        ItemFiles["Item Files<br/>JSON"]
    end

    GameLogic -- "GameSession" --> SGS
    SGS -- "SaveGameDocument" --> DSC
    DSC -- "Characters" --> LCS
    DSC -- "Settings" --> LGS
    DSC -- "Items" --> LIS
    LCS --> JCR
    LGS --> JGSR
    JCR -- "Write/Read" --> CharFiles
    JGSR -- "Write/Read" --> SettingFiles
    LIS -- "Write/Read" --> ItemFiles
    CharFiles -- "Load" --> GameLogic
    SettingFiles -- "Load" --> GameLogic
    ItemFiles -- "Load" --> GameLogic
```
