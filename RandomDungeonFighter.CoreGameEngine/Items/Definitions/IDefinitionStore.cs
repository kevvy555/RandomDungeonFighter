using RandomDungeonFighter.CoreGameEngine.Items.Common;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    public interface IDefinitionStore
    {
        DefinitionVersion DefinitionVersion { get; }
        HardLimitsDef Limits { get; }

        MaterialDef GetMaterial(DefinitionId id);
        PartDef GetPart(DefinitionId id);
        EffectDef GetEffect(DefinitionId id);
        SkillDef GetSkill(DefinitionId id);

        bool TryGetMaterial(DefinitionId id, out MaterialDef material);
        bool TryGetPart(DefinitionId id, out PartDef part);
        bool TryGetEffect(DefinitionId id, out EffectDef effect);
        bool TryGetSkill(DefinitionId id, out SkillDef skill);
    }
}
