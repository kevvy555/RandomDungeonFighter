using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.World.Entities;
using RandomDungeonFighter.CoreGameEngine.World.PlacedObjects;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Services
{
    /// <summary>
    /// Adapter utilities for converting between <see cref="ResourceChunkEntity"/>
    /// and <see cref="MaterialInstance"/> (processing/crafting primitive).
    /// </summary>
    public static class MaterialInstanceAdapter
    {
        /// <summary>
        /// Creates a "raw" MaterialInstance from a material definition.
        /// Used for materials freshly gathered from the world.
        /// </summary>
        public static MaterialInstance CreateRawInstance(
            DefinitionId materialId,
            double massKg,
            IDefinitionStore defs,
            MaterialState state = MaterialState.Solid,
            double purity = 0.7,
            double yield = 1.0)
        {
            var materialDef = defs.GetMaterial(materialId);

            var effectiveProps = new ProcessedMaterialProps(
                Density: materialDef.BaseProps.Density,
                StructuralStrength: materialDef.BaseProps.StructuralStrength,
                Durability: materialDef.BaseProps.Durability,
                Flexibility: materialDef.BaseProps.Flexibility,
                MagicalAffinity: materialDef.BaseProps.MagicalAffinity,
                MagicalConductivity: materialDef.BaseProps.MagicalConductivity,
                Stability: 50.0,
                InherentEssence: 10.0
            );

            var density = materialDef.BaseProps.Density;
            var volume = density > 0.0 ? massKg / density : 0.0;

            return new MaterialInstance(
                MaterialId: materialId,
                State: state,
                MassKg: massKg,
                Volume: volume,
                Purity: purity,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: effectiveProps,
                WarpedSeverity: null,
                Yield: yield
            );
        }

        /// <summary>
        /// Converts a <see cref="ResourceChunkEntity"/> to a <see cref="MaterialInstance"/>
        /// for use in the processing pipeline. Uses chunk mass and volume from physics.
        /// </summary>
        public static MaterialInstance ChunkToInstance(
            ResourceChunkEntity chunk,
            IDefinitionStore defs,
            MaterialState defaultState = MaterialState.Solid)
        {
            var materialDef = defs.GetMaterial(chunk.MaterialId);

            var effectiveProps = new ProcessedMaterialProps(
                Density: materialDef.BaseProps.Density,
                StructuralStrength: materialDef.BaseProps.StructuralStrength,
                Durability: materialDef.BaseProps.Durability,
                Flexibility: materialDef.BaseProps.Flexibility,
                MagicalAffinity: materialDef.BaseProps.MagicalAffinity,
                MagicalConductivity: materialDef.BaseProps.MagicalConductivity,
                Stability: 50.0,
                InherentEssence: 0.0
            );

            return new MaterialInstance(
                MaterialId: chunk.MaterialId,
                State: defaultState,
                MassKg: chunk.Mass,
                Volume: chunk.Volume,
                Purity: chunk.Purity,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: effectiveProps,
                WarpedSeverity: null,
                Yield: chunk.Yield
            );
        }
    }
}
