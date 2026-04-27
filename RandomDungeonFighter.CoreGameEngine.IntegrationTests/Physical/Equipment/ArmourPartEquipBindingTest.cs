using System.Collections.Generic;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Equipment;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Physical.Equipment;

[TestFixture]
public sealed class ArmourPartEquipBindingTest
{
    [TestCase("armour_chestplate", BodyPartType.Torso)]
    [TestCase("armour_helmet", BodyPartType.Head)]
    [TestCase("armour_cloth_mantle", BodyPartType.Shoulder)]
    [TestCase("armour_leather_finger_wrap", BodyPartType.Finger)]
    public void TryResolveBodyPartType_MapsKnownArmourParts(string partId, BodyPartType expected)
    {
        var id = new DefinitionId(partId);
        var ok = ArmourPartEquipBinding.TryResolveBodyPartType(id, out var type);
        Assert.That(ok, Is.True);
        Assert.That(type, Is.EqualTo(expected));
    }

    [Test]
    public void TryResolveBodyPartType_Unknown_ReturnsFalse()
    {
        var ok = ArmourPartEquipBinding.TryResolveBodyPartType(new DefinitionId("armour_unknown"), out _);
        Assert.That(ok, Is.False);
    }

    [TestCase(BodyPartType.Torso, "Cloth", "armour_cloth_chestplate")]
    [TestCase(BodyPartType.Torso, "Leather", "armour_leather_chestplate")]
    [TestCase(BodyPartType.Torso, "Metal", "armour_chestplate")]
    [TestCase(BodyPartType.LowerLeg, "Cloth", "armour_cloth_greave_lower")]
    [TestCase(BodyPartType.Shoulder, "Metal", "armour_pauldron")]
    public void ResolveArmourPartDefinitionId_MatchesLayerAndSlot(
        BodyPartType slot,
        string layer,
        string expectedPartId)
    {
        var id = ArmourPartEquipBinding.ResolveArmourPartDefinitionId(slot, layer);
        Assert.That(id.Value, Is.EqualTo(expectedPartId));
    }

    [Test]
    public void EquipService_WithStandardResolver_AllowsClothLeatherMetalChestplateStackOnTorso()
    {
        var partSvc = new StubPartDefinitionService();
        var matSvc = new StubMaterialDefinitionService();
        var defs = new StubDefinitionStore(partSvc, matSvc);

        var torsoId = EntityId.New();
        var torso = new BodyPartComponent(
            torsoId,
            new DefinitionId("bp_torso"),
            BodyPartType.Torso,
            width: 0.5,
            height: 0.6,
            depth: 0.35,
            densityResolver: id => matSvc.GetMaterialById(id)!.BaseProps.Density);

        var wearCaps = new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Torso] = new BodyPartWearCapability
            {
                CanWear = true,
                CanHold = false,
                MaxWearSlots = 6,
                MaxRings = 0
            }
        };

        var equip = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equip);

        ItemInstance BuildChestplate(DefinitionId materialId)
        {
            var rootPartId = EntityId.New();
            var itemId = EntityId.New();
            var item = new ItemInstance(new SchemaVersion(1), defs.DefinitionVersion, itemId, rootPartId);
            item.Parts[rootPartId] = new ItemPartComponent(
                rootPartId,
                new DefinitionId("armour_chestplate"),
                materialId,
                mq: 50,
                aq: 50,
                Transform3D.Identity,
                new DurabilityState(1.0),
                new InstabilityState(0),
                width: 0.85,
                height: 0.88,
                depth: 0.45,
                densityResolver: id => matSvc.GetMaterialById(id)!.BaseProps.Density);
            return item;
        }

        var cloth = BuildChestplate(new DefinitionId("mat_cloth"));
        var leather = BuildChestplate(new DefinitionId("mat_leather"));
        var metal = BuildChestplate(new DefinitionId("mat_iron"));

        Assert.That(
            equip.Equip(torso, cloth.ItemId, cloth.RootPartId, "Cloth", wearCaps).Success,
            Is.True);
        Assert.That(
            equip.Equip(torso, leather.ItemId, leather.RootPartId, "Leather", wearCaps).Success,
            Is.True);
        Assert.That(
            equip.Equip(torso, metal.ItemId, metal.RootPartId, "Metal", wearCaps).Success,
            Is.True);

        Assert.That(torso.WornItems, Has.Count.EqualTo(3));
    }

    [Test]
    public void EquipService_WithStandardResolver_RejectsOutOfOrderInnerLayerAfterOuter()
    {
        var matSvc = new StubMaterialDefinitionService();
        var torso = new BodyPartComponent(
            EntityId.New(),
            new DefinitionId("bp_torso"),
            BodyPartType.Torso,
            0.5,
            0.6,
            0.35,
            densityResolver: id => matSvc.GetMaterialById(id)!.BaseProps.Density);

        var wearCaps = new Dictionary<BodyPartType, BodyPartWearCapability>
        {
            [BodyPartType.Torso] = new BodyPartWearCapability { CanWear = true, MaxWearSlots = 6 }
        };

        var equip = new EquipService();
        ArmourPartEquipBinding.ApplyStandardWearLayerResolver(equip);

        var defVer = new DefinitionVersion("v1.0");
        var metalItem = CreateSinglePartArmourItem(defVer, new DefinitionId("mat_iron"), mq: 50);
        var clothItem = CreateSinglePartArmourItem(defVer, new DefinitionId("mat_cloth"), mq: 50);

        Assert.That(
            equip.Equip(torso, metalItem.ItemId, metalItem.RootPartId, "Metal", wearCaps).Success,
            Is.True);

        var clothResult = equip.Equip(torso, clothItem.ItemId, clothItem.RootPartId, "Cloth", wearCaps);
        Assert.That(clothResult.Success, Is.False);
        Assert.That(clothResult.Reason, Does.Contain("lighter layer"));
    }

    private static ItemInstance CreateSinglePartArmourItem(DefinitionVersion defsVersion, DefinitionId materialId, int mq)
    {
        var rootPartId = EntityId.New();
        var itemId = EntityId.New();
        var item = new ItemInstance(new SchemaVersion(1), defsVersion, itemId, rootPartId);
        item.Parts[rootPartId] = new ItemPartComponent(
            rootPartId,
            new DefinitionId("armour_chestplate"),
            materialId,
            mq,
            aq: 50,
            Transform3D.Identity,
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: 0.85,
            height: 0.88,
            depth: 0.45,
            densityResolver: _ => 1000.0);
        return item;
    }
}
