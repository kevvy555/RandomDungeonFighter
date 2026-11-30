using System;
using System.Collections.Generic;
using System.Linq;
using RandomDungeonFighter.CoreGameEngine.Combat;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence;

namespace RandomDungeonFighter.CoreGameEngine.Items.Definitions
{
    /// <summary>
    /// Stub service for part definitions until real data is available.
    /// Provides sample parts for testing the crafting UI.
    /// </summary>
    public sealed class StubPartDefinitionService
    {
        private readonly List<PartAuthoringDefinition> _parts = new();
        private readonly PartLibraryStorage _storage;
        private readonly bool _preserveAuthoredLibrary;

        public StubPartDefinitionService()
            : this(new PartLibraryStorage(PartLibraryStorage.GetDefaultPath()))
        {
        }

        public StubPartDefinitionService(PartLibraryStorage storage, bool preserveAuthoredLibrary = false)
        {
            _storage = storage;
            _preserveAuthoredLibrary = preserveAuthoredLibrary;
            LoadFromStorage();
        }

        public event Action? PartsChanged;

        public IReadOnlyList<PartAuthoringDefinition> GetAllParts() => _parts;

        public IReadOnlyList<PartAuthoringDefinition> GetPartsByCategory(PartCategory category)
            => _parts.Where(p => p.Category == category).ToList();

        public PartAuthoringDefinition? GetPartById(string id)
            => _parts.FirstOrDefault(p => p.Id.Value == id);

        public IReadOnlyList<PartDef> GetAllPartDefs()
            => _parts.Select(p => p.ToPartDef()).ToList();

        public void SavePart(PartAuthoringDefinition part)
        {
            ArgumentNullException.ThrowIfNull(part);
            var updated = _parts.ToList();
            var existingIndex = updated.FindIndex(p => p.Id == part.Id);
            if (existingIndex >= 0)
                updated[existingIndex] = part;
            else
                updated.Add(part);
            Commit(updated);
        }

        public void DeletePart(DefinitionId id)
        {
            var updated = _parts.Where(p => p.Id != id).ToList();
            if (updated.Count != _parts.Count)
                Commit(updated);
        }

        private void Commit(List<PartAuthoringDefinition> updated)
        {
            // Publish only after successful storage. Failed saves leave the
            // previous in-memory definition and all derived stores intact.
            _storage.Save(updated);
            _parts.Clear();
            _parts.AddRange(updated);
            PartsChanged?.Invoke();
        }

        public void Reload()
        {
            LoadFromStorage();
            PartsChanged?.Invoke();
        }

        private void LoadFromStorage()
        {
            var exists = System.IO.File.Exists(_storage.FilePath);
            var loaded = _storage.Load(requireValidDocument: _preserveAuthoredLibrary);
            _parts.Clear();
            _parts.AddRange(loaded);

            if (_preserveAuthoredLibrary ? !exists : _parts.Count == 0 || HasStaleFinishingPartTypes())
            {
                _parts.Clear();
                InitializeSampleParts();
                Persist();
            }
        }

        /// <summary>
        /// Detects stale/migrated JSON where finishing parts were saved with a null
        /// CombatDamageType (which <see cref="PartLibraryStorage"/> silently maps to Blunt).
        /// Blade and spear-point finishing parts must never be Blunt — if any of the known
        /// blade/piercing IDs resolve to Blunt the JSON was written by an old schema and
        /// must be re-seeded from the hardcoded defaults.
        /// </summary>
        private bool HasStaleFinishingPartTypes()
        {
            // These finishing part IDs must never be Blunt by design.
            // If any of them are Blunt the JSON is from a pre-CombatDamageType schema.
            var mustBeNonBlunt = new HashSet<string>
            {
                "finish_blade_short",
                "finish_blade_long",
                "finish_axe_head",
                "finish_spear_point"
            };

            return _parts.Any(p => mustBeNonBlunt.Contains(p.Id.Value)
                                   && p.CombatDamageType == WeaponType.Blunt);
        }

        private void Persist()
        {
            _storage.Save(_parts);
            PartsChanged?.Invoke();
        }

        private void InitializeSampleParts()
        {
            // Structural parts
            _parts.Add(CreateDefaultPart(
                id: "struct_pole_short",
                name: "Short Pole",
                category: PartCategory.Structural,
                width: 10,
                height: 100,
                majorAnchors: 2,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.2));

            _parts.Add(CreateDefaultPart(
                id: "struct_pole_long",
                name: "Long Pole",
                category: PartCategory.Structural,
                width: 12,
                height: 200,
                majorAnchors: 2,
                augmentAnchors: 2,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.2));

            _parts.Add(CreateDefaultPart(
                id: "struct_handle",
                name: "Handle",
                category: PartCategory.Structural,
                width: 15,
                height: 60,
                majorAnchors: 2,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.25));

            // Finishing parts
            _parts.Add(CreateDefaultPart(
                id: "finish_blade_short",
                name: "Short Blade",
                category: PartCategory.Finishing,
                width: 30,
                height: 80,
                majorAnchors: 1,
                augmentAnchors: 2,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.9));

            _parts.Add(CreateDefaultPart(
                id: "finish_blade_long",
                name: "Long Blade",
                category: PartCategory.Finishing,
                width: 35,
                height: 150,
                majorAnchors: 1,
                augmentAnchors: 3,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.9));

            _parts.Add(CreateDefaultPart(
                id: "finish_axe_head",
                name: "Axe Head",
                category: PartCategory.Finishing,
                width: 50,
                height: 60,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.85));

            _parts.Add(CreateDefaultPart(
                id: "finish_spear_point",
                name: "Spear Point",
                category: PartCategory.Finishing,
                width: 20,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Piercing,
                contactWeight: 0.9));

            _parts.Add(CreateDefaultPart(
                id: "finish_hammer_head",
                name: "Hammer Head",
                category: PartCategory.Finishing,
                width: 45,
                height: 35,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.85));

            _parts.Add(CreateDefaultPart(
                id: "finish_mace_head",
                name: "Mace Head",
                category: PartCategory.Finishing,
                width: 40,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.9));

            // Augment parts (each needs at least 1 augment anchor as its attach point)
            _parts.Add(CreateDefaultPart(
                id: "aug_gem_small",
                name: "Small Gem",
                category: PartCategory.Augment,
                width: 8,
                height: 8,
                majorAnchors: 0,
                augmentAnchors: 1));

            _parts.Add(CreateDefaultPart(
                id: "aug_spike",
                name: "Spike",
                category: PartCategory.Augment,
                width: 5,
                height: 15,
                majorAnchors: 0,
                augmentAnchors: 1));

            _parts.Add(CreateDefaultPart(
                id: "aug_rune_slot",
                name: "Rune Slot",
                category: PartCategory.Augment,
                width: 10,
                height: 10,
                majorAnchors: 0,
                augmentAnchors: 1));

            // Armour structural parts (single-part items worn on body parts)
            _parts.Add(CreateDefaultPart(
                id: "armour_chestplate",
                name: "Chestplate",
                category: PartCategory.Structural,
                width: 40,
                height: 60,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 5,
                thickness: 0.3));

            _parts.Add(CreateDefaultPart(
                id: "armour_helmet",
                name: "Helmet",
                category: PartCategory.Structural,
                width: 25,
                height: 30,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 25,
                thickness: 0.25));

            _parts.Add(CreateDefaultPart(
                id: "armour_pauldron",
                name: "Pauldron",
                category: PartCategory.Structural,
                width: 20,
                height: 20,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 8,
                thickness: 0.2));

            _parts.Add(CreateDefaultPart(
                id: "armour_gauntlet",
                name: "Gauntlet",
                category: PartCategory.Structural,
                width: 12,
                height: 20,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 10,
                thickness: 0.15));

            _parts.Add(CreateDefaultPart(
                id: "armour_greave",
                name: "Greave",
                category: PartCategory.Structural,
                width: 15,
                height: 40,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 8,
                thickness: 0.2));

            _parts.Add(CreateDefaultPart(
                id: "armour_boot",
                name: "Boot",
                category: PartCategory.Structural,
                width: 12,
                height: 15,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 25,
                thickness: 0.15));
        }

        private static readonly IReadOnlySet<MaterialCategory> StructuralMaterials =
            new HashSet<MaterialCategory> { MaterialCategory.RefinedMetal, MaterialCategory.Organic };
        private static readonly IReadOnlySet<MaterialCategory> FinishingMaterials =
            new HashSet<MaterialCategory> { MaterialCategory.RefinedMetal, MaterialCategory.Crystal, MaterialCategory.Exotic };
        private static readonly IReadOnlySet<MaterialCategory> AugmentMaterials =
            new HashSet<MaterialCategory> { MaterialCategory.Crystal, MaterialCategory.Exotic, MaterialCategory.RefinedMetal };

        private static PartAuthoringDefinition CreateDefaultPart(
            string id,
            string name,
            PartCategory category,
            double width,
            double height,
            int majorAnchors,
            int augmentAnchors,
            double depth = 1.0,
            WeaponType combatDamageType = WeaponType.Blunt,
            double contactWeight = 0.2,
            double thickness = 0.0)
        {
            var anchors = new List<AnchorAuthoringDef>();

            for (int i = 0; i < majorAnchors; i++)
            {
                var t = majorAnchors > 1 ? i / (double)(majorAnchors - 1) : 0.5;
                anchors.Add(new AnchorAuthoringDef(
                    AnchorSlotId: $"major_{i}",
                    Kind: AnchorKind.Major,
                    NormalizedX: 0.5,
                    NormalizedY: t,
                    AllowsMultipleChildren: false,
                    MaxChildren: 1,
                    SnapRadiusLocal: 30.0));
            }

            for (int i = 0; i < augmentAnchors; i++)
            {
                var angle = (Math.PI / 4) + (i / (double)augmentAnchors) * (Math.PI * 2);
                var x = 0.5 + (Math.Cos(angle) * 0.5);
                var y = 0.5 + (Math.Sin(angle) * 0.5);
                anchors.Add(new AnchorAuthoringDef(
                    AnchorSlotId: $"augment_{i}",
                    Kind: AnchorKind.Augment,
                    NormalizedX: x,
                    NormalizedY: y,
                    AllowsMultipleChildren: false,
                    MaxChildren: 1,
                    SnapRadiusLocal: 30.0));
            }

            var allowedCategories = category switch
            {
                PartCategory.Structural => StructuralMaterials,
                PartCategory.Finishing => FinishingMaterials,
                PartCategory.Augment => AugmentMaterials,
                _ => null
            };

            return new PartAuthoringDefinition(
                Id: new DefinitionId(id),
                DisplayName: name,
                Category: category,
                DefaultWidth: width,
                DefaultHeight: height,
                DefaultDepth: depth,
                Anchors: anchors,
                DefaultSprite: null,
                AllowedMaterialCategories: allowedCategories,
                CombatDamageType: combatDamageType,
                ContactWeight: contactWeight,
                Thickness: thickness);
        }
    }
}
