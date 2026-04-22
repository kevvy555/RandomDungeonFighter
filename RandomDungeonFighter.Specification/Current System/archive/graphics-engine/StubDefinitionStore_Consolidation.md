# StubDefinitionStore Consolidation

## Summary
Consolidated two duplicate implementations of `StubDefinitionStore` from GraphicsEngine and Desktop projects into a single implementation in the Core project.

## Changes Made

### 1. Created Core Implementation
- **File**: `RandomDungeonFighter.CoreGameEngine/Items/Definitions/StubDefinitionStore.cs`
- **Namespace**: `RandomDungeonFighter.CoreGameEngine.Items.Definitions`
- **Features**: Combined the best features from both implementations:
  - Error-resilient material lookup with default fallbacks (from GraphicsEngine version)
  - Complete recipe lookup methods (added in earlier refactoring)
  - `GetAllMaterials()` method for UI dropdowns
  - All processing recipe example data

### 2. Removed Duplicate Files
- Removed: `RandomDungeonFighter.GraphicsEngine/Services/StubDefinitionStore.cs`
- Removed: `RandomDungeonFighter.Desktop/Screens/StubDefinitionStore.cs`

### 3. Updated Namespaces
Updated using statements in files that reference StubDefinitionStore:

#### RandomDungeonFighter.GraphicsEngine/Scenes/MainMenu/CraftingWorkshop/ProcessingScene.cs
- Removed: `using RandomDungeonFighter.GraphicsEngine.Services`
- Changed to use: `RandomDungeonFighter.CoreGameEngine.Items.Definitions`
- Added additional namespaces for Processing types:
  - `RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums`
  - `RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces`
  - `RandomDungeonFighter.CoreGameEngine.Items.Processing.Records`
  - `RandomDungeonFighter.CoreGameEngine.Items.Processing.Services`

#### RandomDungeonFighter.GraphicsEngine/Game1.cs
- Added: `using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services`
- StubDefinitionStore now resolved from Core namespace

#### RandomDungeonFighter.Desktop/Game1.cs
- No changes needed - already had `using RandomDungeonFighter.CoreGameEngine.Items.Definitions`
- StubDefinitionStore now resolved from Core namespace

### 4. Core Implementation Details

The consolidated StubDefinitionStore includes:

**Constructors and Initialization:**
- Takes `StubPartDefinitionService` and `StubMaterialDefinitionService` dependencies
- Subscribes to part changes for automatic refresh

**Material Handling:**
- `GetMaterial(DefinitionId)` - Returns default material for null/empty IDs instead of throwing
- `TryGetMaterial(DefinitionId, out MaterialDef)` - Always returns true with fallback
- `GetAllMaterials()` - Returns all materials for UI dropdowns

**Recipe Management:**
- `GetAllRecipes()` - Returns all example recipes
- `GetRecipesForMaterial(DefinitionId)` - Returns recipes for a specific material
- `GetRecipeForMaterialAndProcess(DefinitionId, ProcessType)` - Returns specific recipe
- `GetAvailableProcessTypesForMaterial(DefinitionId)` - Returns available process types

**Example Recipes Included:**
- CrushIronOre (Mechanical)
- SmeltIronOre (Thermal)
- PurifyMithril (Purification)
- StabilizeDragonbone (Stabilisation)
- ExtractCrystalEssence (Extraction)
- ForgeStarsteelWithMagic (Advanced Thermal)

## Benefits

1. **Single Source of Truth**: One implementation to maintain instead of three
2. **Better Location**: Core project is the appropriate place for data access stubs
3. **Consistent Behavior**: All projects now use the same implementation
4. **Easier Maintenance**: Future updates only need to be made in one place
5. **Follows Architecture**: Aligns with project guidelines (Core contains business logic, Graphics contains rendering)

## Build Status
✅ Build successful after consolidation
