using System;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Enums;
using RandomDungeonFighter.CoreGameEngine.Items.Processing.Records;

namespace RandomDungeonFighter.CoreGameEngine.Items.Processing.Services
{
    /// <summary>
    /// Adapter utilities for converting between MaterialStack (inventory primitive)
    /// and MaterialInstance (processing/crafting primitive).
    /// Enables incremental migration and backward compatibility.
    /// </summary>
    public static class MaterialInstanceAdapter
    {
        /// <summary>
        /// Converts a MaterialStack to a MaterialInstance using definition lookup.
        /// Creates a default "unprocessed" instance with Tier 0 and default state.
        /// </summary>
        public static MaterialInstance StackToInstance(
            MaterialStack stack,
            IDefinitionStore defs,
            MaterialState defaultState = MaterialState.Solid)
        {
            var materialDef = defs.GetMaterial(stack.MaterialId);
            
            // Create effective props from base definition
            // In a real implementation, this would apply MQ modifiers
            var effectiveProps = new ProcessedMaterialProps(
                Density: materialDef.BaseProps.Density,
                StructuralStrength: materialDef.BaseProps.StructuralStrength,
                Durability: materialDef.BaseProps.Durability,
                Flexibility: materialDef.BaseProps.Flexibility,
                MagicalAffinity: materialDef.BaseProps.MagicalAffinity,
                MagicalConductivity: materialDef.BaseProps.MagicalConductivity,
                Stability: 50.0, // Default stability (should come from MaterialDef once updated)
                InherentEssence: 0.0 // Default essence (should come from MaterialDef once updated)
            );

            return new MaterialInstance(
                MaterialId: stack.MaterialId,
                State: defaultState,
                Quantity: stack.Quantity,
                Purity: 1.0, // Full purity for unprocessed materials
                ProcessedTier: 0, // Unprocessed
                Tags: ProcessingTag.None,
                EffectiveProps: effectiveProps,
                WarpedSeverity: null
            );
        }

        /// <summary>
        /// Converts a MaterialInstance back to a MaterialStack.
        /// Note: This loses processing information (state, purity, tags, tier).
        /// Should only be used when moving processed materials back to inventory storage.
        /// </summary>
        public static MaterialStack InstanceToStack(MaterialInstance instance)
        {
            // Derive MQ from instance.Purity (mirrors how Yield is derived from instance.Yield)
            var mqInt = (int)Math.Round(instance.Purity * 100.0);
            // Preserve yield so different-yield stacks stay separate in the character bag
            var yieldInt = (int)Math.Round(instance.Yield * 100.0);
            return new MaterialStack(
                MaterialId: instance.MaterialId,
                MQ: mqInt,
                Quantity: instance.Quantity,
                Yield: yieldInt
            );
        }

        /// <summary>
        /// Creates a "raw" MaterialInstance from a material definition.
        /// Used for materials freshly gathered from the world.
        /// </summary>
        public static MaterialInstance CreateRawInstance(
            DefinitionId materialId,
            double quantity,
            IDefinitionStore defs,
            MaterialState state = MaterialState.Solid,
            double purity = 0.7, // Raw materials typically have lower purity
            double yield = 1.0)  // Yield factor (0.01–1.0), determines primary vs waste ratio
        {
            var materialDef = defs.GetMaterial(materialId);

            var effectiveProps = new ProcessedMaterialProps(
                Density: materialDef.BaseProps.Density,
                StructuralStrength: materialDef.BaseProps.StructuralStrength,
                Durability: materialDef.BaseProps.Durability,
                Flexibility: materialDef.BaseProps.Flexibility,
                MagicalAffinity: materialDef.BaseProps.MagicalAffinity,
                MagicalConductivity: materialDef.BaseProps.MagicalConductivity,
                Stability: 50.0, // Default (will come from MaterialDef)
                InherentEssence: 10.0 // Default (will come from MaterialDef)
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
    }
}
