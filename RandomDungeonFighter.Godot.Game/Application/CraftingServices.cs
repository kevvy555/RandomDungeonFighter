using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Facade;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting.Queries;
using RandomDungeonFighter.CoreGameEngine.Items.Derived;
using RandomDungeonFighter.CoreGameEngine.Items.Materials;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Interfaces;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Services;
using RandomDungeonFighter.CoreGameEngine.Items.Validation;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Composition of the existing crafting services, not a separate crafting system.</summary>
public sealed class CraftingServices
{
    public CraftingServices()
    {
        Assembly = new ItemAssemblyService();
        Queries = new AssemblyQueryService();
        Validation = new ValidationService();
        MaterialAggregation = new MaterialAggregationService();
        Derived = new DerivedStatsService(MaterialAggregation);
        Snap = new SnapBuilderFacade(Queries, Assembly, Validation, Derived);
        Fabrication = new PartFabricationService(Validation);
        Analysis = new AssemblyAnalysisService(MaterialAggregation);
        Processing = new Stage1ProcessingService();
    }

    public IItemAssemblyService Assembly { get; }
    public IAssemblyQueryService Queries { get; }
    public IValidationService Validation { get; }
    public IMaterialAggregationService MaterialAggregation { get; }
    public IDerivedStatsService Derived { get; }
    public SnapBuilderFacade Snap { get; }
    public IPartFabricationService Fabrication { get; }
    public IAssemblyAnalysisService Analysis { get; }
    public IStage1ProcessingService Processing { get; }
}
