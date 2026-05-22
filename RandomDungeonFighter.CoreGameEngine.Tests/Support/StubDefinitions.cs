using RandomDungeonFighter.CoreGameEngine.Items.Definitions;

namespace RandomDungeonFighter.CoreGameEngine.Tests.Support;

internal static class StubDefinitions
{
    public static StubDefinitionStore CreateStore() =>
        new(new StubPartDefinitionService(), new StubMaterialDefinitionService());
}
