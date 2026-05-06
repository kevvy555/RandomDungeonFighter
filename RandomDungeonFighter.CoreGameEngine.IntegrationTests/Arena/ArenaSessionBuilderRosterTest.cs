using NUnit.Framework;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.IntegrationTests.Arena;

[TestFixture]
public sealed class ArenaSessionBuilderRosterTest
{
    [Test]
    public void Build_UsesProvidedRosterCharacterId()
    {
        var rosterId = EntityId.New();
        var config = new ArenaConfig(
            Seed: 7,
            RoomSize: 12,
            PlayerLoadout: new CreatureBlueprint(
                SpeciesId: "human",
                Kind: CharacterKind.Player),
            PlayerRosterCharacterId: rosterId);

        var session = ArenaSessionBuilder.Build(config, rosterId);

        Assert.That(session.CharacterId, Is.EqualTo(rosterId));
    }
}
