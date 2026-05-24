using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class CompactBodySilhouetteMapperTest
{
    [Test]
    public void GetRenderColorForPart_UsesWoundColoursEvenWhenHasArmour()
    {
        var part = new CompactBodyPartStateSnapshot
        {
            BodyPartId = EntityId.New(),
            PartType = BodyPartType.Torso,
            SideIndex = 0,
            InstanceOrdinalWithinType = 0,
            DisplayName = "Torso",
            IsPresent = true,
            IsSevered = false,
            HasArmour = true,
            ArmourState = CompactArmourState.Intact,
            WorstVisibleWoundState = CompactBodyPartVisibleState.Healthy,
            IsClickable = true
        };

        var snapshot = new CompactCombatConditionSnapshot
        {
            Blood = new CompactBloodSnapshot { BloodLossState = CompactBloodLossState.CriticalLoss },
            BodyPartStates = new List<CompactBodyPartStateSnapshot> { part }
        };

        var color = CompactBodySilhouetteMapper.GetRenderColorForPart(snapshot, part);
        var expected = CompactBodySilhouetteMapper.BaseColorForWoundState(CompactBodyPartVisibleState.Healthy);

        Assert.That(color, Is.EqualTo(expected));
    }

    [Test]
    public void GetOutermostIntactArmourLayer_ReturnsLastNonDestroyed()
    {
        var part = new CompactBodyPartStateSnapshot
        {
            BodyPartId = EntityId.New(),
            PartType = BodyPartType.Torso,
            SideIndex = 0,
            InstanceOrdinalWithinType = 0,
            DisplayName = "Torso",
            IsPresent = true,
            IsSevered = false,
            HasArmour = true,
            ArmourState = CompactArmourState.Damaged,
            WorstVisibleWoundState = CompactBodyPartVisibleState.Healthy,
            IsClickable = true,
            ArmourLayers = new List<CompactArmourLayerSnapshot>
            {
                new()
                {
                    LayerIndex = 0,
                    MaterialCategory = "Cloth",
                    DurabilityRatio = 0.5f,
                    IsDestroyed = false
                },
                new()
                {
                    LayerIndex = 1,
                    MaterialCategory = "Metal",
                    DurabilityRatio = 1f,
                    IsDestroyed = true
                },
                new()
                {
                    LayerIndex = 2,
                    MaterialCategory = "Plate",
                    DurabilityRatio = 0.8f,
                    IsDestroyed = false
                }
            }
        };

        var outer = CompactBodySilhouetteMapper.GetOutermostIntactArmourLayer(part);
        Assert.That(outer, Is.Not.Null);
        Assert.That(outer!.MaterialCategory, Is.EqualTo("Plate"));
    }

    [Test]
    public void GetRenderColorForPart_CriticalBloodLoss_DoesNotTintUnarmouredPart()
    {
        var part = new CompactBodyPartStateSnapshot
        {
            BodyPartId = EntityId.New(),
            PartType = BodyPartType.Torso,
            SideIndex = 0,
            InstanceOrdinalWithinType = 0,
            DisplayName = "Torso",
            IsPresent = true,
            IsSevered = false,
            HasArmour = false,
            ArmourState = CompactArmourState.Absent,
            WorstVisibleWoundState = CompactBodyPartVisibleState.Healthy,
            IsClickable = true
        };

        var snapshot = new CompactCombatConditionSnapshot
        {
            Blood = new CompactBloodSnapshot { BloodLossState = CompactBloodLossState.CriticalLoss },
            BodyPartStates = new List<CompactBodyPartStateSnapshot> { part }
        };

        var color = CompactBodySilhouetteMapper.GetRenderColorForPart(snapshot, part);
        var baseColor = CompactBodySilhouetteMapper.BaseColorForWoundState(CompactBodyPartVisibleState.Healthy);

        Assert.That(color, Is.EqualTo(baseColor));
    }

    [Test]
    public void Build_MapsTorsoAndBilateralLimbs()
    {
        var torsoId = EntityId.New();
        var snapshot = new CompactCombatConditionSnapshot
        {
            Blood = new CompactBloodSnapshot { BloodLossState = CompactBloodLossState.Stable },
            BodyPartStates =
            [
                new CompactBodyPartStateSnapshot
                {
                    BodyPartId = torsoId,
                    PartType = BodyPartType.Torso,
                    SideIndex = 0,
                    InstanceOrdinalWithinType = 0,
                    DisplayName = "Torso",
                    IsPresent = true,
                    IsSevered = false,
                    HasArmour = false,
                    ArmourState = CompactArmourState.Absent,
                    WorstVisibleWoundState = CompactBodyPartVisibleState.Healthy,
                    IsClickable = true
                },
                new CompactBodyPartStateSnapshot
                {
                    BodyPartId = EntityId.New(),
                    PartType = BodyPartType.UpperArm,
                    SideIndex = 0,
                    InstanceOrdinalWithinType = 0,
                    DisplayName = "Left upper arm",
                    IsPresent = true,
                    IsSevered = false,
                    HasArmour = false,
                    ArmourState = CompactArmourState.Absent,
                    WorstVisibleWoundState = CompactBodyPartVisibleState.Cut,
                    IsClickable = true
                }
            ]
        };

        var map = CompactBodySilhouetteMapper.Build(snapshot);

        Assert.That(map[CompactBodyRegion.Torso].PrimaryPart?.BodyPartId, Is.EqualTo(torsoId));
        Assert.That(map[CompactBodyRegion.LeftUpperArm].PrimaryPart?.WorstVisibleWoundState,
            Is.EqualTo(CompactBodyPartVisibleState.Cut));
        Assert.That(map[CompactBodyRegion.RightUpperArm].PrimaryPart?.WorstVisibleWoundState,
            Is.EqualTo(CompactBodyPartVisibleState.Cut));
    }

    [Test]
    public void BaseColorForArmourState_DamagedIsLighterThanIntact()
    {
        var intact = CompactBodySilhouetteMapper.BaseColorForArmourState(CompactArmourState.Intact);
        var damaged = CompactBodySilhouetteMapper.BaseColorForArmourState(CompactArmourState.Damaged);
        Assert.That(damaged.R + damaged.G + damaged.B, Is.GreaterThan(intact.R + intact.G + intact.B));
    }
}
