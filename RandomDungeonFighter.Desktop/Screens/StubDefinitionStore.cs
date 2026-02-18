using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.Core.Items.Common;
using RandomDungeonFighter.Core.Items.Definitions;

namespace RandomDungeonFighter.Desktop.Screens
{
    /// <summary>
    /// Stub definition store that wraps our existing stub services for testing.
    /// This bridges the gap between UI stub services and Core's IDefinitionStore interface.
    /// </summary>
    public sealed class StubDefinitionStore : IDefinitionStore
    {
        private readonly StubPartDefinitionService _partService;
        private readonly StubMaterialDefinitionService _materialService;
        private readonly Dictionary<DefinitionId, PartDef> _partDefs = new();

        public DefinitionVersion DefinitionVersion { get; } = new DefinitionVersion("v1.0");
        
        public HardLimitsDef Limits { get; } = new HardLimitsDef(
            MaxTotalParts: 50,
            MaxStructuralParts: 20,
            MaxFinishingParts: 15,
            MaxAugmentParts: 30,
            MaxMajorLinks: 100,
            MaxMajorDepth: 10,
            MaxCycles: 5,
            MaxMultiFinishingPerMajorAnchor: 3,
            MaxAugmentsPerHostPart: 8,
            MaxAugmentNestingDepth: 3,
            MaxTotalAugments: 30,
            MaxActiveAmplifiers: 10,
            MaxReinforcementMultiplierPerJoint: 3.0,
            MaxPassiveDrainFractionPerMinute: 0.5,
            InstabilityMax: 1000,
            InstabilityCriticalThreshold: 750,
            InstabilityCollapseThreshold: 900,
            MaxPartScaleMultiplier: 3.0,
            MaxItemExtentTiles: 10.0,
            MaxItemMass: 500.0,
            MQMin: 0,
            MQMax: 100,
            AQMin: 0,
            AQMax: 100,
            MaxStrengthMultiplierFromMQ: 2.0,
            MaxDurabilityMultiplierFromMQ: 2.0,
            MaxConductivityMultiplierFromMQ: 2.0,
            MaxDensityReductionFromMQ: 0.5,
            MaxAnchorToleranceMultiplierFromAQ: 2.0,
            MaxHandlingDemandReductionFromAQ: 0.5,
            MaxReinforcementDrainReductionFromAQ: 0.5,
            MaxEdgePrecisionBonusFromAQ: 0.3,
            MaxSimultaneousStatusEffectsFromItem: 10,
            MaxStacksPerEffectType: 5,
            MaxTotalDamageMultiplierFromEffects: 3.0,
            MaxOnHitLifeforceRestoreFraction: 0.2,
            MinHandlingRatioToInitiateAttack: 0.5,
            ReinforcementLifeforceCostPerStress: 0.1,
            MaxDetachCascadeIterations: 10,
            MaxStress: 1000.0
        );

        public StubDefinitionStore(StubPartDefinitionService partService, StubMaterialDefinitionService materialService)
        {
            _partService = partService;
            _materialService = materialService;
            
            // Convert stub parts to real PartDef format
            ConvertStubParts();
        }

        private void ConvertStubParts()
        {
            foreach (var stubPart in _partService.GetAllParts())
            {
                // Create anchors based on stub's anchor counts
                var anchors = new List<AnchorDef>();
                
                // Major anchors
                for (int i = 0; i < stubPart.MajorAnchorCount; i++)
                {
                    anchors.Add(new AnchorDef(
                        AnchorSlotId: $"major_{i}",
                        Kind: AnchorKind.Major,
                        AllowsMultipleChildren: false,
                        MaxChildren: 1,
                        Visual: null
                    ));
                }
                
                // Augment anchors
                for (int i = 0; i < stubPart.AugmentAnchorCount; i++)
                {
                    anchors.Add(new AnchorDef(
                        AnchorSlotId: $"augment_{i}",
                        Kind: AnchorKind.Augment,
                        AllowsMultipleChildren: false,
                        MaxChildren: 1,
                        Visual: null
                    ));
                }

                var partDef = new PartDef(
                    Id: new DefinitionId(stubPart.Id),
                    DisplayName: stubPart.Name,
                    Category: stubPart.Category,
                    Anchors: anchors,
                    Effects: Array.Empty<EffectBinding>(),
                    DefaultSprite: null
                );

                _partDefs[partDef.Id] = partDef;
            }
        }

        public MaterialDef GetMaterial(DefinitionId id)
        {
            var material = _materialService.GetMaterialById(id);
            if (material == null)
                throw new InvalidOperationException($"Material {id} not found");
            return material;
        }

        public PartDef GetPart(DefinitionId id)
        {
            if (!_partDefs.TryGetValue(id, out var part))
                throw new InvalidOperationException($"Part {id} not found");
            return part;
        }

        public EffectDef GetEffect(DefinitionId id)
        {
            throw new NotImplementedException("Effects not implemented in stub");
        }

        public SkillDef GetSkill(DefinitionId id)
        {
            throw new NotImplementedException("Skills not implemented in stub");
        }

        public bool TryGetMaterial(DefinitionId id, out MaterialDef material)
        {
            material = _materialService.GetMaterialById(id);
            return material != null;
        }

        public bool TryGetPart(DefinitionId id, out PartDef part)
        {
            return _partDefs.TryGetValue(id, out part);
        }

        public bool TryGetEffect(DefinitionId id, out EffectDef effect)
        {
            effect = null;
            return false;
        }

        public bool TryGetSkill(DefinitionId id, out SkillDef skill)
        {
            skill = null;
            return false;
        }
    }
}
