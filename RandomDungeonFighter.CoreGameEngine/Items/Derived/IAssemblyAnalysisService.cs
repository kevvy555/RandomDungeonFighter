using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;

namespace RandomDungeonFighter.CoreGameEngine.Items.Derived
{
    public interface IAssemblyAnalysisService
    {
        AssemblyAnalysisResult Analyze(
            ItemInstance item,
            CharacterInstance wielder,
            IDefinitionStore defs);
    }
}
