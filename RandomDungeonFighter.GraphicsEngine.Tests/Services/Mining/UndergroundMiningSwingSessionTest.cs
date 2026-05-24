using System.Reflection;
using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Animation;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;
using RandomDungeonFighter.CoreGameEngine.Services.Mining;
using RandomDungeonFighter.GraphicsEngine.Scenes;
using RandomDungeonFighter.GraphicsEngine.Services.Mining;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Mining;

[TestFixture]
public sealed class UndergroundMiningSwingSessionTest
{
    [Test]
    public void Session_stores_striking_phase_and_attack_metadata()
    {
        var session = new UndergroundMiningSwingSession
        {
            Phase = UndergroundMiningSwingPhase.Striking,
            MiningAttackId = AttackId.MiningOverhead,
            AttackSpeedScale = 1.25f,
            Character = new Character { Id = EntityId.New() },
            Weapon = null!,
            Wielder = null!,
            Interval = 0.42f,
            GripStyle = GripStyle.OneHandMedium,
            ParticipatingHandCount = 1,
            DamageResolved = false
        };

        Assert.Multiple(() =>
        {
            Assert.That(session.Phase, Is.EqualTo(UndergroundMiningSwingPhase.Striking));
            Assert.That(session.MiningAttackId, Is.EqualTo(AttackId.MiningOverhead));
            Assert.That(session.AttackSpeedScale, Is.EqualTo(1.25f).Within(1e-4f));
            Assert.That(session.DamageResolved, Is.False);
            Assert.That(session.ParticipatingHandCount, Is.EqualTo(1));
        });
    }

    [Test]
    public void ToSwingContext_maps_session_fields_for_contact_sampling()
    {
        var character = new Character { Id = EntityId.New() };
        var weapon = new ItemInstance(
            new SchemaVersion(1),
            new DefinitionVersion("v1"),
            EntityId.New(),
            EntityId.New());
        var session = new UndergroundMiningSwingSession
        {
            Phase = UndergroundMiningSwingPhase.Recovering,
            MiningAttackId = AttackId.MiningAngled,
            AttackSpeedScale = 0.9f,
            Character = character,
            Weapon = weapon,
            Wielder = character,
            Interval = 0.55f,
            GripStyle = GripStyle.TwoHandHeavy,
            ParticipatingHandCount = 2,
            DamageResolved = true
        };

        var method = typeof(MiningSwingHandler).GetMethod(
            "ToSwingContext",
            BindingFlags.NonPublic | BindingFlags.Static);
        Assert.That(method, Is.Not.Null);

        var ctx = method!.Invoke(null, [session])!;
        Assert.That(ctx, Is.Not.Null);

        Assert.Multiple(() =>
        {
            Assert.That(Get(ctx, "HasWeapon"), Is.True);
            Assert.That(Get(ctx, "Character"), Is.SameAs(character));
            Assert.That(Get(ctx, "Weapon"), Is.SameAs(weapon));
            Assert.That(Get(ctx, "Wielder"), Is.SameAs(character));
            Assert.That(Get(ctx, "Interval"), Is.EqualTo(0.55f).Within(1e-4f));
            Assert.That(Get(ctx, "GripStyle"), Is.EqualTo(GripStyle.TwoHandHeavy));
            Assert.That(Get(ctx, "ParticipatingHandCount"), Is.EqualTo(2));
        });
    }

    private static object? Get(object target, string propertyName) =>
        target.GetType().GetProperty(propertyName, BindingFlags.Instance | BindingFlags.Public)!
            .GetValue(target);
}
