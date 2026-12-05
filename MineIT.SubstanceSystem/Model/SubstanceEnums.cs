namespace MineIT.SubstanceSystem.Model;

public enum ElementArchetype
{
    Metal,
    Silicate,
    Carbon,
    Organic,
    Water,
    Salt,
    Volatile,
}

public enum ProgressionTier
{
    P0,
    P1,
}

public enum SubstanceOrigin
{
    Raw,
    Processed,
}

public enum SubstanceType
{
    Element,
    Compound,
    Alloy,
    Composite,
    Mixture,
}

public enum CompositionStructure
{
    Fundamental,
    ChemicallyBonded,
    HomogeneousBlend,
    MatrixReinforced,
    LooseMixture,
}

public enum ThermalBehaviour
{
    ChangesState,
    Decomposes,
    Burns,
}

public enum StandardState
{
    Solid,
    Liquid,
    Gas,
}

public enum SubstanceState
{
    Solid,
    Liquid,
    Gas,
    Plasma,
}

public enum DiscoveryStage
{
    Surveyed,
    Analyzed,
}

public enum RarityBand
{
    Abundant,
    Common,
    Uncommon,
    Rare,
    VeryRare,
    UltraRare,
    Legendary,
    Anomalous,
    Unique,
}
