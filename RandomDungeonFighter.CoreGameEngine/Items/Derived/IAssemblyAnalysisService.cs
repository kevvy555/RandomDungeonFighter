using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Physical;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    public interface IAssemblyAnalysisService
    {
        AssemblyAnalysisResult Analyze(
            ItemInstance item,
            ICreatureStats wielder,
            IDefinitionStore defs);
    }
}
