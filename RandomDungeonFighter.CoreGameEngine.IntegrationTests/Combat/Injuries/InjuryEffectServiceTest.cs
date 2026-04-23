using System.Collections.Generic;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Injuries;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Combat.Injuries;

[TestFixture]
public sealed class InjuryEffectServiceTest
{
    private sealed class FakeDefService : IInjuryEffectDefinitionService
    {
        private readonly InjuryEffectDefinition? _def;

        public FakeDefService(InjuryEffectDefinition? def) => _def = def;

        public InjuryEffectDefinition? GetDefinition(string speciesId) => _def;
    }

    [Test]
    public void ComputeEffects_WithDefinitionServiceOverload_UsesGenericSpeciesWhenEmpty()
    {
        var creature = new CreatureEntity { SpeciesId = "" };
        var hand = new BodyPartComponent(
            EntityId.New(), new DefinitionId("mat_flesh"), BodyPartType.Hand,
            width: 0.2, height: 0.2, depth: 0.2)
        {
            CurrentWound = WoundSeverity.Severed
        };
        creature.SetBodyParts(new[] { hand });

        var definition = new InjuryEffectDefinition
        {
            SpeciesId = "generic",
            Effects = new List<BodyPartInjuryEffect>
            {
                new()
                {
                    PartType = BodyPartType.Hand,
                    MinSeverity = WoundSeverity.Severed,
                    AffectedStat = "AttackSpeed",
                    Multiplier = 0.5,
                    Cumulative = false,
                    SpecialEffect = InjurySpecialEffectIds.DropHeldItem
                }
            }
        };

        var svc = new InjuryEffectService();
        var defSvc = new FakeDefService(definition);

        var mods = svc.ComputeEffects(creature, defSvc);

        Assert.That(mods.AttackSpeedMultiplier, Is.EqualTo(0.5));
        Assert.That(mods.SpecialEffects, Does.Contain(InjurySpecialEffectIds.DropHeldItem));
    }
}
