using System.Collections.Generic;
using Microsoft.Xna.Framework;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Rendering;

[TestFixture]
public sealed class CompactBodySilhouetteMapperTest
{
    [Test]
    public void GetRenderColorForPart_CriticalBloodLoss_DoesNotTintArmouredPart()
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

        Assert.That(color, Is.EqualTo(CompactBodySilhouetteMapper.BaseColorForArmourState(CompactArmourState.Intact)));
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
}
