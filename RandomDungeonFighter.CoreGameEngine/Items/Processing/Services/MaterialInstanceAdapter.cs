using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;
using RandomDungeonFighter.CoreGameEngine.Physical;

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
            double quantity,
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

            return new MaterialInstance(
                MaterialId: materialId,
                State: state,
                Quantity: quantity,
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
        /// for use in the processing pipeline. Uses chunk mass as quantity and chunk purity/yield directly.
        /// </summary>
        public static MaterialInstance ChunkToInstance(
            ResourceChunkEntity chunk,
            IDefinitionStore defs,
            MaterialState defaultState = MaterialState.Solid)
        {
            if(chunk.ProcessingState is { } processed)
                return new MaterialInstance(chunk.MaterialId,processed.State,chunk.Mass,chunk.Purity,
                    processed.ProcessedTier,processed.Tags,processed.EffectiveProps,processed.WarpedSeverity,chunk.Yield);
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
                Quantity: chunk.Mass,
                Purity: chunk.Purity,
                ProcessedTier: 0,
                Tags: ProcessingTag.None,
                EffectiveProps: effectiveProps,
                WarpedSeverity: null,
                Yield: chunk.Yield
            );
        }

        /// <summary>Preserves the legacy workshop's input property scale, and
        /// retains exact output state for subsequent processing steps.</summary>
        public static MaterialInstance WorkshopInput(ResourceChunkEntity chunk,IDefinitionStore defs,double quantity)
        {
            var material=defs.GetAllMaterials().FirstOrDefault(m=>m.Id==chunk.MaterialId)
                ??throw new InvalidOperationException("Material definition is unavailable.");
            var b=material.BaseProps;
            var state=chunk.ProcessingState;
            return new MaterialInstance(chunk.MaterialId,state?.State??MaterialState.Solid,quantity,
                state is null?Math.Round(Math.Clamp(chunk.Purity,0,1),2):chunk.Purity,
                state?.ProcessedTier??0,state?.Tags??ProcessingTag.None,
                state?.EffectiveProps??new ProcessedMaterialProps(b.Density,b.StructuralStrength*100,b.Durability*100,
                    b.Flexibility*100,b.MagicalAffinity*100,b.MagicalConductivity*100,b.Stability,b.InherentEssence),
                state?.WarpedSeverity,state is null?Math.Clamp(chunk.Yield,.01,1):chunk.Yield);
        }

        public static ResourceChunkEntity WorkshopOutput(MaterialInstance output,IDefinitionStore defs)
        {
            var material=defs.GetAllMaterials().FirstOrDefault(m=>m.Id==output.MaterialId)
                ??throw new InvalidOperationException("Output material definition is unavailable.");
            if(!double.IsFinite(output.Quantity)||output.Quantity<=0||!output.IsValidPurity||!output.IsValidYield||
                !output.IsValidWarpedSeverity||!double.IsFinite(material.BaseProps.Density)||material.BaseProps.Density<=0)
                throw new InvalidOperationException("Invalid physical output.");
            var chunk=ResourceChunkService.CreateFromMass(output.MaterialId,output.Quantity,material.BaseProps.Density,
                output.Purity,output.Yield);
            chunk.ProcessingState=new MaterialProcessingState(output.State,output.ProcessedTier,output.Tags,
                output.EffectiveProps,output.WarpedSeverity);
            return chunk;
        }
    }
}
