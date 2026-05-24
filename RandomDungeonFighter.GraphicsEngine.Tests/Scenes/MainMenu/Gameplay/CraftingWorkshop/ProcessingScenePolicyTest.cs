using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Gameplay.CraftingWorkshop;

[TestFixture]
public sealed class ProcessingScenePolicyTest
{
    [TestCase(0, false, false, 1, 0, null, ProcessingScenePolicy.BeginProcessingBlockReason.EmptyQueue)]
    [TestCase(1, false, false, 1, 0, null, ProcessingScenePolicy.BeginProcessingBlockReason.NoRecipe)]
    [TestCase(2, true, true, 2, 0, null, ProcessingScenePolicy.BeginProcessingBlockReason.MixedMaterialTypes)]
    [TestCase(1, true, true, 1, 5, 4.0, ProcessingScenePolicy.BeginProcessingBlockReason.InsufficientEssence)]
    [TestCase(1, true, true, 1, 0, 10.0, ProcessingScenePolicy.BeginProcessingBlockReason.None)]
    public void ResolveBeginProcessingBlock_maps_guards(
        int queueCount, bool hasRecipe, bool combine, int distinctIds, double magic, double? essence,
        ProcessingScenePolicy.BeginProcessingBlockReason expected)
    {
        Assert.That(
            ProcessingScenePolicy.ResolveBeginProcessingBlock(queueCount, hasRecipe, combine, distinctIds, magic, essence),
            Is.EqualTo(expected));
    }

    [Test]
    public void FormatCombineError_and_warn_cover_block_reasons()
    {
        Assert.That(
            ProcessingScenePolicy.FormatCombineError(ProcessingScenePolicy.BeginProcessingBlockReason.MixedMaterialTypes),
            Does.Contain("like materials"));
        Assert.That(
            ProcessingScenePolicy.FormatBeginProcessingWarn(ProcessingScenePolicy.BeginProcessingBlockReason.EmptyQueue),
            Does.Contain("empty"));
        Assert.That(
            ProcessingScenePolicy.FormatBeginProcessingWarn(ProcessingScenePolicy.BeginProcessingBlockReason.None),
            Is.Null);
    }

    [Test]
    public void SelectProcessInputs_respects_combine_flag()
    {
        var id = new DefinitionId("iron");
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var a = new MaterialInstance(id, MaterialState.Solid, 1, 1, 0.9, 0, ProcessingTag.None, props, null, 1);
        var b = a with { MassKg = 2 };
        var queue = new List<MaterialInstance> { a, b };

        Assert.That(ProcessingScenePolicy.SelectProcessInputs(false, queue), Has.Count.EqualTo(1));
        Assert.That(ProcessingScenePolicy.SelectProcessInputs(true, queue), Has.Count.EqualTo(2));
    }

    [Test]
    public void CountDistinctMaterialIds_counts_unique_materials()
    {
        var idA = new DefinitionId("a");
        var idB = new DefinitionId("b");
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var queue = new[]
        {
            new MaterialInstance(idA, MaterialState.Solid, 1, 1, 1, 0, ProcessingTag.None, props, null, 1),
            new MaterialInstance(idA, MaterialState.Solid, 1, 1, 1, 0, ProcessingTag.None, props, null, 1),
            new MaterialInstance(idB, MaterialState.Solid, 1, 1, 1, 0, ProcessingTag.None, props, null, 1),
        };
        Assert.That(ProcessingScenePolicy.CountDistinctMaterialIds(queue), Is.EqualTo(2));
    }

    [Test]
    public void ConsolidateMaterialStacks_merges_matching_stacks()
    {
        var id = new DefinitionId("mat_iron");
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var a = new MaterialInstance(id, MaterialState.Solid, 1.0, 1.0, 0.5, 1, ProcessingTag.None, props, null, 1.0);
        var b = a with { MassKg = 2.0, Volume = 2.0 };
        var result = ProcessingScenePolicy.ConsolidateMaterialStacks(new[] { a, b });
        Assert.That(result, Has.Count.EqualTo(1));
        Assert.That(result[0].MassKg, Is.EqualTo(3.0).Within(1e-6));
    }

    [Test]
    public void MaterialStackKeyEqualityComparer_treats_near_purity_as_equal()
    {
        var comparer = ProcessingScenePolicy.MaterialStackKeyEqualityComparer.Instance;
        var keyA = new ProcessingScenePolicy.MaterialStackKey(
            new DefinitionId("m"), MaterialState.Solid, 0.8500001, 0, ProcessingTag.None, null, 1);
        var keyB = new ProcessingScenePolicy.MaterialStackKey(
            new DefinitionId("m"), MaterialState.Solid, 0.8500002, 0, ProcessingTag.None, null, 1);
        Assert.That(comparer.Equals(keyA, keyB), Is.True);
    }

    [Test]
    public void FormatProcessOutcome_covers_known_values()
    {
        Assert.That(ProcessingScenePolicy.FormatProcessOutcome(ProcessOutcome.Success), Is.EqualTo("SUCCESS"));
        Assert.That(ProcessingScenePolicy.FormatProcessOutcome((ProcessOutcome)999), Is.EqualTo("UNKNOWN OUTCOME"));
    }

    [Test]
    public void Essence_and_inventory_rules()
    {
        Assert.That(ProcessingScenePolicy.ShouldShowEssenceExtractionOverlay(ProcessType.Extraction, MaterialState.Energy), Is.True);
        Assert.That(ProcessingScenePolicy.ShouldAddOutputToInventory(ProcessType.Extraction, MaterialState.Energy), Is.False);
        Assert.That(ProcessingScenePolicy.ShouldPersistResourceChunk(0), Is.False);
        Assert.That(ProcessingScenePolicy.ClampChunkPurity(2), Is.EqualTo(1).Within(1e-6));
    }

    [Test]
    public void GetProcessTypeName_maps_known_types()
    {
        Assert.That(ProcessingScenePolicy.GetProcessTypeName(ProcessType.Thermal), Is.EqualTo("Thermal"));
        Assert.That(ProcessingScenePolicy.GetProcessTypeName((ProcessType)999), Is.EqualTo("999"));
    }

    [Test]
    public void Display_formatters_emit_expected_fragments()
    {
        Assert.That(ProcessingScenePolicy.FormatForceRequiredLabel(1200), Does.Contain("1200"));
        Assert.That(ProcessingScenePolicy.FormatHeatRangeLabel(100, 500), Does.Contain("100"));
        Assert.That(ProcessingScenePolicy.FormatHeatOrForceValueLabel(42, true), Does.EndWith("N"));
        Assert.That(ProcessingScenePolicy.FormatMagicInfusionRiskTier(60), Is.EqualTo("High"));
        Assert.That(ProcessingScenePolicy.FormatScrapYieldPreview(2.5, "Iron"), Does.Contain("Iron"));
    }

    [Test]
    public void Debug_visualization_helpers_toggle_and_format()
    {
        var flags = new ProcessingScenePolicy.ProcessingDebugVisualization { ShowMainLayout = false };
        Assert.That(ProcessingScenePolicy.ShouldShowDebugTable("MainLayout", flags), Is.False);
        Assert.That(ProcessingScenePolicy.FormatDebugOverlay(flags), Does.StartWith("DEBUG:"));
        ProcessingScenePolicy.ToggleDebugSection(flags, ProcessingScenePolicy.ProcessingDebugSection.InventoryTable);
        Assert.That(flags.ShowInventoryTable, Is.False);
        var toggled = ProcessingScenePolicy.ToggleAllDebugSections(flags);
        Assert.That(toggled.ShowMainLayout, Is.True);
        var tint = ProcessingScenePolicy.ResolveDebugTableTint("OutputPanel", true);
        Assert.That(tint.A, Is.GreaterThan(0));
    }

    [Test]
    public void PlanQueueMaterialTransfers_splits_and_queues_stacks()
    {
        var id = new DefinitionId("iron");
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var full = new MaterialInstance(id, MaterialState.Solid, 5, 5, 1, 0, ProcessingTag.None, props, null, 1);
        var steps = ProcessingScenePolicy.PlanQueueMaterialTransfers(7, new[] { full });
        Assert.That(steps, Has.Count.EqualTo(1));
        Assert.That(steps[0].Kind, Is.EqualTo(ProcessingScenePolicy.MaterialQueueTransferKind.QueueEntireStack));

        var partialSteps = ProcessingScenePolicy.PlanQueueMaterialTransfers(2, new[] { full });
        Assert.That(partialSteps[0].Kind, Is.EqualTo(ProcessingScenePolicy.MaterialQueueTransferKind.QueuePartialSplit));
        Assert.That(partialSteps[0].QueuedInstance.MassKg, Is.EqualTo(2).Within(1e-6));
        Assert.That(partialSteps[0].UpdatedInventoryInstance!.MassKg, Is.EqualTo(3).Within(1e-6));
    }

    [Test]
    public void BuildProcessRequest_uses_force_for_mechanical()
    {
        var recipe = ExampleProcessingRecipes.CrushIronOre;
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var input = new MaterialInstance(
            new DefinitionId("iron"), MaterialState.Solid, 1, 1, 1, 0, ProcessingTag.None, props, null, 1);
        var request = ProcessingScenePolicy.BuildProcessRequest(recipe, new[] { input }, false, 500, 10);
        Assert.That(request.ForceSetting, Is.EqualTo(500));
        Assert.That(request.HeatSetting, Is.Null);
    }

    [Test]
    public void IsEligibleScrap_requires_active_scrap_with_mass()
    {
        var obj = new PlacedObject
        {
            MaterialId = new DefinitionId("scrap"),
            Mass = 1f,
            IsScrap = true,
            IsActive = true,
        };
        Assert.That(ProcessingScenePolicy.IsEligibleScrap(obj), Is.True);
        obj.IsActive = false;
        Assert.That(ProcessingScenePolicy.IsEligibleScrap(obj), Is.False);
    }

    [Test]
    public void MatchesMaterialNameFilter_is_case_insensitive()
    {
        Assert.That(ProcessingScenePolicy.MatchesMaterialNameFilter("iro", "Iron Ore"), Is.True);
        Assert.That(ProcessingScenePolicy.MatchesMaterialNameFilter(null, "Iron Ore"), Is.True);
        Assert.That(ProcessingScenePolicy.MatchesMaterialNameFilter("gold", "Iron Ore"), Is.False);
    }

    [Test]
    public void ResolveYieldGradeColor_maps_tiers()
    {
        Assert.That(ProcessingScenePolicy.ResolveYieldGradeColor("High"), Is.EqualTo((0, 200, 0)));
        Assert.That(ProcessingScenePolicy.ResolveYieldGradeColor("Low")!.Value.G, Is.EqualTo(60));
        Assert.That(ProcessingScenePolicy.ResolveYieldGradeColor("Medium")!.Value.G, Is.EqualTo(180));
        Assert.That(ProcessingScenePolicy.ResolveYieldGradeColor(null)!.Value.R, Is.EqualTo(200));
    }

    [Test]
    public void ToggleDebugSection_toggles_each_section()
    {
        var flags = new ProcessingScenePolicy.ProcessingDebugVisualization();
        foreach (ProcessingScenePolicy.ProcessingDebugSection section in Enum.GetValues<ProcessingScenePolicy.ProcessingDebugSection>())
        {
            var before = GetSectionVisible(flags, section);
            ProcessingScenePolicy.ToggleDebugSection(flags, section);
            Assert.That(GetSectionVisible(flags, section), Is.EqualTo(!before));
        }
    }

    [Test]
    public void BuildPredictionRequest_builds_single_input_request()
    {
        var recipe = ExampleProcessingRecipes.CrushIronOre;
        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var input = new MaterialInstance(
            new DefinitionId("iron"), MaterialState.Solid, 1, 1, 1, 0, ProcessingTag.None, props, null, 1);
        var request = ProcessingScenePolicy.BuildPredictionRequest(recipe, input, 200, 5);
        Assert.That(request.Inputs, Has.Count.EqualTo(1));
        Assert.That(request.CombineOutputs, Is.False);
    }

    [Test]
    public void Label_formatters_cover_recipe_display_fields()
    {
        Assert.That(ProcessingScenePolicy.FormatOptimalHeatLabel(450), Does.Contain("450"));
        Assert.That(ProcessingScenePolicy.FormatRequiredStateLabel(MaterialState.Liquid), Does.Contain("Liquid"));
        Assert.That(ProcessingScenePolicy.FormatMinTierLabel(2), Does.Contain("2"));
        Assert.That(ProcessingScenePolicy.FormatEssenceHeader(12.5), Does.Contain("12.5"));
        Assert.That(ProcessingScenePolicy.FormatEssenceExtractedLabel(8), Does.Contain("8"));
        Assert.That(ProcessingScenePolicy.FormatDestabilisationLabel(0.12), Does.Contain("%"));
        Assert.That(ProcessingScenePolicy.FormatCatastrophicLabel(0.03), Does.Contain("%"));
        Assert.That(ProcessingScenePolicy.FormatPotentialModifiersLabel(1.5), Does.Contain("1.5"));
        Assert.That(ProcessingScenePolicy.FormatMagicInfusionRiskTier(10), Is.EqualTo("Low"));
        Assert.That(ProcessingScenePolicy.FormatMagicInfusionRiskTier(30), Is.EqualTo("Moderate"));
    }

    [Test]
    public void Queue_clamp_and_partial_volume_helpers()
    {
        Assert.That(ProcessingScenePolicy.ClampRequestedQueueAmount(10, 3), Is.EqualTo(3));
        Assert.That(ProcessingScenePolicy.HasPositiveMassToQueue(0), Is.False);
        Assert.That(ProcessingScenePolicy.HasPositiveMassToQueue(0.01), Is.True);
        Assert.That(ProcessingScenePolicy.ComputePartialTakeVolume(4, 8, 2), Is.EqualTo(4).Within(1e-6));

        var props = new ProcessedMaterialProps(1, 1, 1, 1, 1, 1, 1, 1);
        var instance = new MaterialInstance(
            new DefinitionId("iron"), MaterialState.Solid, 4, 8, 1, 0, ProcessingTag.None, props, null, 1);
        var queued = ProcessingScenePolicy.BuildPartialQueuedInstance(instance, 2, 4);
        var remainder = ProcessingScenePolicy.BuildPartialInventoryRemainder(instance, 2, 4);
        Assert.That(queued.MassKg, Is.EqualTo(2));
        Assert.That(remainder.MassKg, Is.EqualTo(2));
        Assert.That(remainder.Volume, Is.EqualTo(4));
    }

    [Test]
    public void ResolveDefaultHeatOrForce_returns_recipe_optimal()
    {
        var recipe = ExampleProcessingRecipes.SmeltIronOre;
        Assert.That(ProcessingScenePolicy.ResolveDefaultHeatOrForce(recipe), Is.EqualTo(recipe.HeatWindow!.H_opt));
        Assert.That(ProcessingScenePolicy.ResolveDefaultHeatOrForce(null), Is.Null);
    }

    [Test]
    public void Chunk_clamp_and_material_creation()
    {
        Assert.That(ProcessingScenePolicy.ClampChunkYield(0), Is.EqualTo(0.01).Within(1e-6));
        Assert.That(ProcessingScenePolicy.ClampChunkYield(5), Is.EqualTo(1).Within(1e-6));

        var def = new MaterialDef(
            new DefinitionId("test_mat"),
            "Test",
            new MaterialProps(1000, 50, 50, 50, 0, 0, 50, 10));
        var created = ProcessingScenePolicy.CreateMaterialInstanceFromDefinition(def, 2.0, MaterialState.Liquid);
        Assert.That(created, Is.Not.Null);
        Assert.That(created!.State, Is.EqualTo(MaterialState.Liquid));
        Assert.That(created.MassKg, Is.EqualTo(2));
        Assert.That(ProcessingScenePolicy.CreateMaterialInstanceFromDefinition(null!, 1), Is.Null);
    }

    [Test]
    public void MaterialStackKeyEqualityComparer_handles_nullable_doubles()
    {
        Assert.That(
            ProcessingScenePolicy.MaterialStackKeyEqualityComparer.EqualNullableDouble(null, null),
            Is.True);
        Assert.That(
            ProcessingScenePolicy.MaterialStackKeyEqualityComparer.EqualNullableDouble(1.0, 1.00005),
            Is.True);
        Assert.That(
            ProcessingScenePolicy.MaterialStackKeyEqualityComparer.EqualNullableDouble(1.0, 2.0),
            Is.False);

        var key = new ProcessingScenePolicy.MaterialStackKey(
            new DefinitionId("m"), MaterialState.Solid, 0.5, 0, ProcessingTag.None, 0.1, 1);
        Assert.That(key.GetHashCode(), Is.Not.EqualTo(0));
    }

    [Test]
    public void ShouldShowDebugTable_unknown_key_defaults_true()
    {
        var flags = new ProcessingScenePolicy.ProcessingDebugVisualization();
        Assert.That(ProcessingScenePolicy.ShouldShowDebugTable("Unknown", flags), Is.True);
        var tint = ProcessingScenePolicy.ResolveDebugTableTint("Unknown", true);
        Assert.That(tint.A, Is.EqualTo(0));
    }

    [Test]
    public void GetProcessTypeName_maps_all_known_types()
    {
        Assert.That(ProcessingScenePolicy.GetProcessTypeName(ProcessType.Mechanical), Is.EqualTo("Mechanical"));
        Assert.That(ProcessingScenePolicy.GetProcessTypeName(ProcessType.Purification), Is.EqualTo("Purification"));
        Assert.That(ProcessingScenePolicy.GetProcessTypeName(ProcessType.Stabilisation), Is.EqualTo("Stabilisation"));
        Assert.That(ProcessingScenePolicy.GetProcessTypeName(ProcessType.Extraction), Is.EqualTo("Extraction"));
    }

    private static bool GetSectionVisible(
        ProcessingScenePolicy.ProcessingDebugVisualization flags,
        ProcessingScenePolicy.ProcessingDebugSection section) =>
        section switch
        {
            ProcessingScenePolicy.ProcessingDebugSection.MainLayout => flags.ShowMainLayout,
            ProcessingScenePolicy.ProcessingDebugSection.InventoryTable => flags.ShowInventoryTable,
            ProcessingScenePolicy.ProcessingDebugSection.ProcessingQueue => flags.ShowProcessingQueue,
            ProcessingScenePolicy.ProcessingDebugSection.SelectedMaterial => flags.ShowSelectedMaterial,
            ProcessingScenePolicy.ProcessingDebugSection.CenterPanel => flags.ShowCenterPanel,
            ProcessingScenePolicy.ProcessingDebugSection.OutputPanel => flags.ShowOutputPanel,
            ProcessingScenePolicy.ProcessingDebugSection.ResourceBar => flags.ShowResourceBar,
            _ => false,
        };
}
