using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Containers;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Items;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Items.Persistence.Mapping;

public sealed class DtoMapping_ItemTest
{
    [Test]
    public void RoundTripRetainsCompartmentAndPhysicalEquipmentState()
    {
        var part = new ItemPartComponent(EntityId.New(), new("part"), new("mat_iron"), 50, 50,
            Transform3D.Identity, new DurabilityState(.6), new InstabilityState(0), .1, .1, .1);
        var child = EntityId.New();
        part.Compartment = new Compartment
        {
            SourcePartId = part.PartId, DisplayName = "Pouch", MaxVolume = 4, MaxWeight = 2,
            CurrentVolume = 1, CurrentWeight = .1, IsDetachable = true
        };
        part.Compartment.Contents.Add(child);
        var bodyPart = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), new DefinitionVersion("1.0"), EntityId.New(), part.PartId)
        {
            IsWearable = true, IsPlaceable = true, IsScrap = true, EquipMode = EquipMode.Separable,
            PhysicalLifecycleState = LifecycleState.Damaged,
            ArmourCoverage = new() { new ArmourPartCoverage
            {
                ItemPartId = part.PartId, BodyPartId = bodyPart, CoveragePercent = .75f,
                ThicknessAtPart = .02f, Durability = .4f, MaxDurability = 1
            } }
        };
        item.Parts.Add(part.PartId, part);
        var restored = item.ToDto().ToDomain();
        var restoredPart = restored.Parts[part.PartId];
        Assert.That(restored.ItemId, Is.EqualTo(item.ItemId));
        Assert.That(restored.IsWearable && restored.IsPlaceable && restored.IsScrap, Is.True);
        Assert.That(restored.EquipMode, Is.EqualTo(EquipMode.Separable));
        Assert.That(restored.PhysicalLifecycleState, Is.EqualTo(LifecycleState.Damaged));
        Assert.That(restoredPart.Durability.Current01, Is.EqualTo(.6));
        Assert.That(restoredPart.Compartment!.DisplayName, Is.EqualTo("Pouch"));
        Assert.That(restoredPart.Compartment.SourcePartId, Is.EqualTo(part.PartId));
        Assert.That(restoredPart.Compartment.Contents, Does.Contain(child));
        Assert.That(restoredPart.Compartment.CurrentVolume, Is.EqualTo(1));
        Assert.That(restoredPart.Compartment.CurrentWeight, Is.EqualTo(.1));
        Assert.That(restored.ArmourCoverage!.Single().BodyPartId, Is.EqualTo(bodyPart));
        Assert.That(restored.ArmourCoverage.Single().Durability, Is.EqualTo(.4f));
    }
    [Test]
    public void StressAndMagicRoundTripAreIndependentSnapshots()
    {
        var item=new ItemInstance(new SchemaVersion(1),new DefinitionVersion("1.0"),EntityId.New(),EntityId.New());
        item.StressState.CurrentStress=42;item.StressState.MaxTolerance=77;
        item.StressState.ConnectionStress["joint"]=8;
        item.MagicState.CurrentEnergy=9;item.MagicState.MaxEnergy=80;
        item.MagicState.InstabilityLevel=.3;item.MagicState.IsMagicDependent=true;
        item.MagicState.PassiveDrainPerMinuteEstimate=2;item.MagicState.MagicDependentJoints.Add("joint");
        var dto=item.ToDto();
        item.StressState.ConnectionStress["joint"]=99;item.MagicState.MagicDependentJoints.Clear();
        var restored=dto.ToDomain();
        Assert.That(restored.StressState.CurrentStress,Is.EqualTo(42));
        Assert.That(restored.StressState.MaxTolerance,Is.EqualTo(77));
        Assert.That(restored.StressState.ConnectionStress["joint"],Is.EqualTo(8));
        Assert.That(restored.MagicState.CurrentEnergy,Is.EqualTo(9));
        Assert.That(restored.MagicState.MaxEnergy,Is.EqualTo(80));
        Assert.That(restored.MagicState.InstabilityLevel,Is.EqualTo(.3));
        Assert.That(restored.MagicState.IsMagicDependent,Is.True);
        Assert.That(restored.MagicState.PassiveDrainPerMinuteEstimate,Is.EqualTo(2));
        Assert.That(restored.MagicState.MagicDependentJoints,Is.EquivalentTo(new[]{"joint"}));
    }
}
