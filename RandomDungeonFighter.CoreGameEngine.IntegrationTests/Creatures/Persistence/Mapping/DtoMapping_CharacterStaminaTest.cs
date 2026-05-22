using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Persistence.Dto;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Creatures.Persistence.Mapping;

[TestFixture]
public sealed class DtoMapping_CharacterStaminaTest
{
    [Test]
    public void Stamina_RoundTrip_PreservesDrainedStaminaAndExhaustionDebt()
    {
        var character = new Character
        {
            Id = EntityId.New(),
            Name = "Test",
            StaminaCurrent = 12.5,
            StaminaMax = 100.0,
            StaminaRegenPerSecond = 22.0,
            ExhaustionDebt = 7.25,
        };

        var dto = character.ToDto();
        var restored = dto.ToDomain();

        Assert.That(restored.StaminaCurrent, Is.EqualTo(12.5).Within(1e-6));
        Assert.That(restored.StaminaMax, Is.EqualTo(100.0).Within(1e-6));
        Assert.That(restored.StaminaRegenPerSecond, Is.EqualTo(22.0).Within(1e-6));
        Assert.That(restored.ExhaustionDebt, Is.EqualTo(7.25).Within(1e-6));
    }

    [Test]
    public void Stamina_LegacyDtoWithoutMax_UsesDefaults()
    {
        var dto = new CharacterDto
        {
            CharacterId = Guid.NewGuid().ToString(),
            Name = "Legacy",
            Stamina = new StaminaDto { Current = 0, Max = 0 },
        };

        var restored = dto.ToDomain();

        Assert.That(restored.StaminaMax, Is.EqualTo(100.0));
        Assert.That(restored.StaminaCurrent, Is.EqualTo(100.0));
        Assert.That(restored.StaminaRegenPerSecond, Is.EqualTo(30.0));
    }
}
