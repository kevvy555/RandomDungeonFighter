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
        Assert.That(PlayerSwingCatalog.CycleOrder[0], Is.EqualTo(PlayerSwingKind.MiningAngled));
        Assert.That(PlayerSwingCatalog.CycleOrder[1], Is.EqualTo(PlayerSwingKind.MiningOverhead));
        Assert.That(PlayerSwingCatalog.CycleOrder[2], Is.EqualTo(PlayerSwingKind.CombatSide));
        Assert.That(PlayerSwingCatalog.CycleOrder[3], Is.EqualTo(PlayerSwingKind.CombatForward));
        Assert.That(PlayerSwingCatalog.CycleOrder[4], Is.EqualTo(PlayerSwingKind.CombatWhirl));
    }

    [Test]
    public void GetNext_cycles_all_five()
    {
        var k = PlayerSwingKind.MiningAngled;
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.MiningOverhead));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatSide));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatForward));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.CombatWhirl));
        k = PlayerSwingCatalog.GetNext(k);
        Assert.That(k, Is.EqualTo(PlayerSwingKind.MiningAngled));
    }

    [Test]
    public void TryGetCombatAttackId_maps_combat_kinds_only()
    {
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.MiningAngled, out _), Is.False);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.MiningOverhead, out _), Is.False);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatForward, out var f) && f == AttackId.Forward, Is.True);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatSide, out var s) && s == AttackId.Side, Is.True);
        Assert.That(PlayerSwingCatalog.TryGetCombatAttackId(PlayerSwingKind.CombatWhirl, out var w) && w == AttackId.Whirl, Is.True);
    }

    [Test]
    public void GetHudLabel_uses_ascii_bracketed_family()
    {
        Assert.That(PlayerSwingCatalog.GetHudLabel(PlayerSwingKind.MiningAngled), Does.Contain("(mining)"));
        Assert.That(PlayerSwingCatalog.GetHudLabel(PlayerSwingKind.MiningOverhead), Does.Contain("(mining)"));
        Assert.That(PlayerSwingCatalog.GetHudLabel(PlayerSwingKind.CombatForward), Does.Contain("(combat)"));
    }

    [Test]
    public void GetMiningAttackId_maps_mining_kinds_correctly()
    {
        Assert.That(PlayerSwingCatalog.GetMiningAttackId(PlayerSwingKind.MiningAngled), Is.EqualTo(AttackId.MiningAngled));
        Assert.That(PlayerSwingCatalog.GetMiningAttackId(PlayerSwingKind.MiningOverhead), Is.EqualTo(AttackId.MiningOverhead));
    }

    [Test]
    public void IsMiningKind_identifies_both_mining_swing_kinds()
    {
        Assert.That(PlayerSwingCatalog.IsMiningKind(PlayerSwingKind.MiningAngled), Is.True);
        Assert.That(PlayerSwingCatalog.IsMiningKind(PlayerSwingKind.MiningOverhead), Is.True);
        Assert.That(PlayerSwingCatalog.IsMiningKind(PlayerSwingKind.CombatForward), Is.False);
        Assert.That(PlayerSwingCatalog.IsMiningKind(PlayerSwingKind.CombatSide), Is.False);
        Assert.That(PlayerSwingCatalog.IsMiningKind(PlayerSwingKind.CombatWhirl), Is.False);
    }
}