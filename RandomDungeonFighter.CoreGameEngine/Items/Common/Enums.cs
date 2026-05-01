namespace RandomDungeonFighter.CoreGameEngine.Items.Common
{
    public enum GameMode { PvE, PvP }

    public enum AnchorKind { Major, Augment, Grip }

    public enum PartCategory { Structural, Finishing, Augment }

    /// <summary>
    /// Semantic assembly role for structural parts.
    /// Lets data define whether a structural part is a weapon frame,
    /// armour shell, or a generic/furniture structure.
    /// </summary>
    public enum StructuralAssemblyRole
    {
        Unspecified,
        WeaponFrame,
        WearableArmour,
        ContainerFrame,
        FurnitureFrame,
        GeneralFrame
    }

    /// <summary>
    /// Semantic assembly role for finishing parts.
    /// Distinguishes weapon striking heads from decorative or generic finishing.
    /// </summary>
    public enum FinishingAssemblyRole
    {
        Unspecified,
        WeaponStriking,
        SurfaceOrnament,
        GeneralFinishing
    }

    public enum ItemLifecycleState
    {
        Draft,
        Finalized,
        Invalid,
        Broken
    }

    public enum EffectCategory
    {
        DamageModifier,
        Status,
        Structural,
        Resource
    }

    public enum TriggerType
    {
        OnAttackInitiation,
        OnImpact,
        OnHeavyStrike,
        OnReinforcementActivation,
        Passive
    }

    public enum StackingRule
    {
        DoesNotStack,
        StackUpToN,
        ReplaceWeaker,
        RefreshDuration
    }

    public enum ValidationScope
    {
        Crafting,
        Assembly,
        Equip,
        Runtime,
        Load,
        MultiplayerReceive,
        PvPEntry
    }

    /// <summary>
    /// High-level category used by the inventory UI to separate materials from crafted items.
    /// </summary>
    public enum ItemCategory
    {
        Material,
        Item,
        BodyPart,
        Worn
    }

    /// <summary>
    /// Classifies materials for part-creation restrictions.
    /// Parts define which categories they accept via AllowedMaterialCategories.
    /// </summary>
    public enum MaterialCategory
    {
        Raw,
        RefinedMetal,
        Organic,
        Crystal,
        Rock,
        Waste,
        Intermediate,
        Exotic
    }
}
