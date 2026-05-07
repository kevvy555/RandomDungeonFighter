using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Combat.Motion;
using RandomDungeonFighter.CoreGameEngine.Combat.Swing;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Combat.Swing;

[TestFixture]
public sealed class PlayerSwingCatalogTest
{
    [Test]
    public void Cycle_order_matches_design()
    {
        Assert.That(PlayerSwingCatalog.CycleOrder[0], Is.EqualTo(PlayerSwingKind.MiningFullForce));
        Assert.That(PlayerSwingCatalog.CycleOrder[1], Is.EqualTo(PlayerSwingKind.CombatSide));
        Assert.That(PlayerSwingCatalog.CycleOrder[2], Is.EqualTo(PlayerSwingKind.CombatForward));
        Assert.That(PlayerSwingCatalog.CycleOrder[3], Is.EqualTo(PlayerSwingKind.CombatWhirl));
    }

    [Test]
    public void GetNext_cycles_all_four()
    {
        var k = PlayerSwingKind.MiningFullForce;
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatSide));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatForward));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatWhirl));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.MiningFullForce));
    }

    [Test]
    public void TryGetCombatAttackId_maps_combat_kinds_only()
    {
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.MiningFullForce, out _), Is.False);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatForward, out var f) && f == AttackId.Forward, Is.True);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatSide, out var s) && s == AttackId.Side, Is.True);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatWhirl, out var w) && w == AttackId.Whirl, Is.True);
    }

    [Test]
    public void GetHudLabel_uses_ascii_bracketed_family()
    {
        Assert.That(PlayerSwingCatalog.GetHudLabel(PlayerSwingKind.MiningFullForce), Does.Contain("(mining)"));
        Assert.That(PlayerSwingCatalog.GetHudLabel(PlayerSwingKind.CombatForward), Does.Contain("(combat)"));
    }
}