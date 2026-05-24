using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Creatures.Monsters;

[TestFixture]
public sealed class MonsterBudgetTest
{
    [Test]
    public void ComputeLevelBudget_depth_zero_is_at_least_base_budget()
    {
        var budget = MonsterBudget.ComputeLevelBudget(0, new Random(1));
        Assert.That(budget, Is.GreaterThanOrEqualTo(MonsterBudget.BaseBudget));
        Assert.That(budget, Is.LessThanOrEqualTo(MonsterBudget.MaxBudgetCap));
    }

    [Test]
    public void ComputeLevelBudget_increases_with_depth()
    {
        var shallow = MonsterBudget.ComputeLevelBudget(0, new Random(5), baseBudget: 500, multiplier: 1f);
        var deep = MonsterBudget.ComputeLevelBudget(10, new Random(5), baseBudget: 500, multiplier: 1f);
        Assert.That(deep, Is.GreaterThan(shallow));
    }

    [Test]
    public void ComputeCost_is_at_least_one()
    {
        var cost = MonsterBudget.ComputeCost(health: 50, baseDamage: 0, speed: 3,
            strength: 10, dexterity: 8, intelligence: 5);
        Assert.That(cost, Is.GreaterThanOrEqualTo(1));
    }

    [Test]
    public void CanAfford_allows_up_to_ten_percent_overshoot()
    {
        const int budget = 1000;
        var maxAllowed = (int)Math.Ceiling(budget * 1.1);
        Assert.That(MonsterBudget.CanAfford(budget, spent: budget, cost: maxAllowed - budget), Is.True);
        Assert.That(MonsterBudget.CanAfford(budget, spent: budget, cost: maxAllowed - budget + 1), Is.False);
    }
}
