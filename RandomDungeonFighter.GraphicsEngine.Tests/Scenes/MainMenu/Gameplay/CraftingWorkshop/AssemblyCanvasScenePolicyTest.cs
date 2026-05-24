using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Crafting;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.GraphicsEngine.Scenes.MainMenu.Gameplay.CraftingWorkshop;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Scenes.MainMenu.Gameplay.CraftingWorkshop;

[TestFixture]
public sealed class AssemblyCanvasScenePolicyTest
{
    [Test]
    public void IsEmptyEntityId_detects_guid_empty()
    {
        Assert.That(AssemblyCanvasScenePolicy.IsEmptyEntityId(new EntityId(Guid.Empty)), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.IsEmptyEntityId(EntityId.New()), Is.False);
    }

    [Test]
    public void Delete_guards_block_invalid_operations()
    {
        Assert.That(AssemblyCanvasScenePolicy.CanAttemptDeletePart(null, EntityId.New()), Is.False);
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), EntityId.New());
        var root = item.RootPartId;
        Assert.That(AssemblyCanvasScenePolicy.IsRootPart(root, root), Is.True);
        Assert.That(
            AssemblyCanvasScenePolicy.ResolveDeleteStrategy(partHasConnections: true),
            Is.EqualTo(AssemblyCanvasScenePolicy.DeletePartStrategy.DetachViaService));
    }

    [Test]
    public void PartHasConnections_detects_parent_or_child()
    {
        var parent = EntityId.New();
        var child = EntityId.New();
        var connections = new List<ConnectionInstance>
        {
            new(parent, child, AnchorKind.Major, "slot-a"),
        };
        Assert.That(AssemblyCanvasScenePolicy.PartHasConnections(connections, child), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.PartHasConnections(connections, EntityId.New()), Is.False);
    }

    [Test]
    public void Snap_preview_and_apply_guards()
    {
        Assert.That(AssemblyCanvasScenePolicy.ShouldSkipSnapPreview(true, false), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.CanApplySnap(null, EntityId.New()), Is.False);
        Assert.That(
            AssemblyCanvasScenePolicy.ResolveAnchorKindForCategory(PartCategory.Augment),
            Is.EqualTo(AnchorKind.Augment));
    }

    [Test]
    public void Layout_and_placement_math_are_deterministic()
    {
        var layout = AssemblyCanvasScenePolicy.ComputeThreeColumnLayout(1920);
        Assert.That(layout.LeftPanelWidth, Is.GreaterThan(0));
        Assert.That(layout.CanvasWidth + layout.LeftPanelWidth + layout.SummaryPanelWidth, Is.LessThan(1920));

        var first = AssemblyCanvasScenePolicy.ComputeLoosePartPlacementOffset(0);
        Assert.That(first.X, Is.EqualTo(100f));
        var second = AssemblyCanvasScenePolicy.ComputeLoosePartPlacementOffset(1);
        Assert.That(second.X, Is.Not.EqualTo(first.X).Within(0.01f));
    }

    [Test]
    public void Hit_test_selects_closest_part_in_bounds()
    {
        var near = EntityId.New();
        var far = EntityId.New();
        var probes = new[]
        {
            new AssemblyCanvasScenePolicy.PartHitProbe(near, 10, 10, 20, 20),
            new AssemblyCanvasScenePolicy.PartHitProbe(far, 200, 200, 10, 10),
        };
        var selected = AssemblyCanvasScenePolicy.TrySelectClosestPart(12, 12, probes);
        Assert.That(selected, Is.EqualTo(near));
    }

    [Test]
    public void Finalize_and_material_guards()
    {
        Assert.That(AssemblyCanvasScenePolicy.ValidateFinalizeItemName("  "), Is.EqualTo("Name is required."));
        Assert.That(AssemblyCanvasScenePolicy.ShouldBlockFinalizeForLifecycle(ItemLifecycleState.Broken), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.ShouldEnableFinalizeButton(true), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.ComputePartMaterialCost(2, 3), Is.EqualTo(600).Within(1e-6));
        Assert.That(AssemblyCanvasScenePolicy.HasSufficientMaterial(500, 600), Is.False);
    }

    [Test]
    public void Status_message_formatters_include_part_name()
    {
        Assert.That(AssemblyCanvasScenePolicy.FormatCannotDeleteRootMessage(), Does.Contain("root"));
        Assert.That(AssemblyCanvasScenePolicy.FormatSnapStatusMessage("Handle"), Does.Contain("Handle"));
        Assert.That(AssemblyCanvasScenePolicy.FormatSnapFailureMessage(new[] { "overlap" }), Does.Contain("overlap"));
    }

    [Test]
    public void MaterialSummaryStillAvailable_requires_positive_mass()
    {
        var id = new DefinitionId("iron");
        var selected = new MaterialSummary(id, 0, 0, 0, 0, 0);
        var summaries = new[] { new MaterialSummary(id, 0, 0, 0, 0, 0) };
        Assert.That(AssemblyCanvasScenePolicy.MaterialSummaryStillAvailable(summaries, selected), Is.False);
        summaries = new[] { new MaterialSummary(id, 5, 0, 0, 0, 0) };
        Assert.That(AssemblyCanvasScenePolicy.MaterialSummaryStillAvailable(summaries, selected), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.MaterialSummaryStillAvailable(summaries, null), Is.False);
    }

    [Test]
    public void PartExists_detects_dictionary_membership()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root);
        item.Parts[root] = new ItemPartComponent(
            root,
            new DefinitionId("part_blade"),
            new DefinitionId("mat_iron"),
            mq: 50,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1),
            new InstabilityState(0),
            width: 0.1,
            height: 0.2,
            depth: 0.05);
        Assert.That(AssemblyCanvasScenePolicy.PartExists(item, root), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.PartExists(item, EntityId.New()), Is.False);
    }

    [Test]
    public void ShouldPromoteNewPartToRoot_when_root_missing_from_parts()
    {
        var root = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1"), EntityId.New(), root);
        Assert.That(AssemblyCanvasScenePolicy.ShouldPromoteNewPartToRoot(item, EntityId.New()), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.ResolveSelectionAfterDelete(root), Is.EqualTo(root));
    }

    [Test]
    public void ComputeHitHalfExtent_enforces_minimum()
    {
        Assert.That(AssemblyCanvasScenePolicy.ComputeHitHalfExtent(4, 0.1), Is.EqualTo(AssemblyCanvasScenePolicy.MinimumHitHalfExtent));
        Assert.That(AssemblyCanvasScenePolicy.ComputeHitHalfExtent(40, 1), Is.EqualTo(20f));
    }

    [Test]
    public void Material_deduction_helpers()
    {
        Assert.That(AssemblyCanvasScenePolicy.MaterialDeductionSucceeded(99, 100), Is.True);
        Assert.That(AssemblyCanvasScenePolicy.MaterialDeductionSucceeded(50, 100), Is.False);
    }

    [Test]
    public void Remaining_status_and_finalize_messages()
    {
        Assert.That(AssemblyCanvasScenePolicy.FormatDraggingStatusMessage("Blade"), Does.Contain("Blade"));
        Assert.That(AssemblyCanvasScenePolicy.FormatPlacedStatusMessage("Blade"), Does.Contain("Placed"));
        Assert.That(AssemblyCanvasScenePolicy.FormatInsufficientMaterialMessage(10, 4), Does.Contain("10"));
        Assert.That(AssemblyCanvasScenePolicy.FormatAddedPartStatusMessage("Grip"), Does.Contain("Grip"));
        Assert.That(AssemblyCanvasScenePolicy.FormatBlockedFinalizeLifecycleMessage(ItemLifecycleState.Invalid), Does.Contain("Invalid"));
        Assert.That(AssemblyCanvasScenePolicy.FormatFinalizeFailureMessage(new[] { "weak joint" }), Does.Contain("weak joint"));
        Assert.That(AssemblyCanvasScenePolicy.ValidateFinalizeItemName("Sword"), Is.Null);
        Assert.That(AssemblyCanvasScenePolicy.ShouldEnableFinalizeButton(false), Is.False);
    }

    [Test]
    public void ResolveAnchorKindForCategory_defaults_structural_and_finishing_to_major()
    {
        Assert.That(AssemblyCanvasScenePolicy.ResolveAnchorKindForCategory(PartCategory.Structural), Is.EqualTo(AnchorKind.Major));
        Assert.That(AssemblyCanvasScenePolicy.ResolveAnchorKindForCategory(PartCategory.Finishing), Is.EqualTo(AnchorKind.Major));
        Assert.That(AssemblyCanvasScenePolicy.ResolveAnchorKindForCategory((PartCategory)999), Is.EqualTo(AnchorKind.Major));
    }

    [Test]
    public void TrySelectClosestPart_returns_null_when_no_hit()
    {
        var probes = new[]
        {
            new AssemblyCanvasScenePolicy.PartHitProbe(EntityId.New(), 100, 100, 5, 5),
        };
        Assert.That(AssemblyCanvasScenePolicy.TrySelectClosestPart(0, 0, probes), Is.Null);
    }

    [Test]
    public void ResolveDeleteStrategy_without_connections_removes_directly()
    {
        Assert.That(
            AssemblyCanvasScenePolicy.ResolveDeleteStrategy(partHasConnections: false),
            Is.EqualTo(AssemblyCanvasScenePolicy.DeletePartStrategy.RemoveDirectly));
    }
}
