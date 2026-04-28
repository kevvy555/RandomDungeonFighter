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

        public StubPartDefinitionService()
            : this(new PartLibraryStorage(PartLibraryStorage.GetDefaultPath()))
        {
        }

        public StubPartDefinitionService(PartLibraryStorage storage)
        {
            _storage = storage;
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
            var existingIndex = _parts.FindIndex(p => p.Id == part.Id);
            if (existingIndex >= 0)
                _parts[existingIndex] = part;
            else
                _parts.Add(part);

            Persist();
        }

        public void DeletePart(DefinitionId id)
        {
            _parts.RemoveAll(p => p.Id == id);
            Persist();
        }

        public void Reload()
        {
            LoadFromStorage();
            PartsChanged?.Invoke();
        }

        private void LoadFromStorage()
        {
            _parts.Clear();
            _parts.AddRange(_storage.Load());

            if (_parts.Count == 0 || HasStaleFinishingPartTypes() || HasLegacyArmourScale())
            {
                _parts.Clear();
                InitializeSampleParts();
                Persist();
            }
        }

        /// <summary>
        /// Detects stale/migrated JSON where finishing parts were saved with a null
        /// CombatDamageType (which <see cref="PartLibraryStorage"/> silently maps to Blunt).
        /// Blade and spear-point finishing parts must never be Blunt ÔÇö if any of the known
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

        /// <summary>
        /// Detects legacy armour dimensions authored in oversized pseudo-units
        /// (e.g. chestplate 40x60x5) instead of metres.
        /// When detected, the sample library is re-seeded with metre-scale defaults.
        /// </summary>
        private bool HasLegacyArmourScale()
        {
            var armourIds = new HashSet<string>(StringComparer.Ordinal)
            {
                "armour_chestplate",
                "armour_helmet",
                "armour_pauldron",
                "armour_gauntlet",
                "armour_greave",
                "armour_boot",
                "armour_cloth_chestplate",
                "armour_cloth_helmet",
                "armour_cloth_pauldron",
                "armour_cloth_gauntlet",
                "armour_cloth_greave",
                "armour_cloth_boot",
                "armour_cloth_mantle",
                "armour_cloth_greave_lower",
                "armour_cloth_hand_wrap",
                "armour_cloth_finger_wrap",
                "armour_leather_chestplate",
                "armour_leather_helmet",
                "armour_leather_pauldron",
                "armour_leather_gauntlet",
                "armour_leather_greave",
                "armour_leather_boot",
                "armour_leather_mantle",
                "armour_leather_greave_lower",
                "armour_leather_hand_wrap",
                "armour_leather_finger_wrap"
            };

            return _parts.Any(p =>
                armourIds.Contains(p.Id.Value)
                && (p.DefaultWidth > 2.0 || p.DefaultHeight > 2.0 || p.DefaultDepth > 2.0));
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
                contactWeight: 0.2,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/OakWood")));

            _parts.Add(CreateDefaultPart(
                id: "struct_pole_long",
                name: "Long Pole",
                category: PartCategory.Structural,
                width: 12,
                height: 200,
                majorAnchors: 2,
                augmentAnchors: 2,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.2,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Yew")));

            _parts.Add(CreateDefaultPart(
                id: "struct_handle",
                name: "Handle",
                category: PartCategory.Structural,
                width: 15,
                height: 60,
                majorAnchors: 2,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.25,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/AshWood")));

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
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/SwordBlade2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_blade_long",
                name: "Long Blade",
                category: PartCategory.Finishing,
                width: 35,
                height: 150,
                majorAnchors: 1,
                augmentAnchors: 3,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/SwordBlade6")));

            _parts.Add(CreateDefaultPart(
                id: "finish_axe_head",
                name: "Axe Head",
                category: PartCategory.Finishing,
                width: 50,
                height: 60,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead")));

            _parts.Add(CreateDefaultPart(
                id: "finish_spear_point",
                name: "Spear Point",
                category: PartCategory.Finishing,
                width: 20,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Piercing,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/Spearhead2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_hammer_head",
                name: "Hammer Head",
                category: PartCategory.Finishing,
                width: 45,
                height: 35,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_mace_head",
                name: "Mace Head",
                category: PartCategory.Finishing,
                width: 40,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead3")));

            // Augment parts (each needs at least 1 augment anchor as its attach point)
            _parts.Add(CreateDefaultPart(
                id: "aug_gem_small",
                name: "Small Gem",
                category: PartCategory.Augment,
                width: 8,
                height: 8,
                majorAnchors: 0,
                augmentAnchors: 1,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Augment/BlueGem")));

            _parts.Add(CreateDefaultPart(
                id: "aug_spike",
                name: "Spike",
                category: PartCategory.Augment,
                width: 5,
                height: 15,
                majorAnchors: 0,
                augmentAnchors: 1,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Augment/RedGem")));

            _parts.Add(CreateDefaultPart(
                id: "aug_rune_slot",
                name: "Rune Slot",
                category: PartCategory.Augment,
                width: 10,
                height: 10,
                majorAnchors: 0,
                augmentAnchors: 1,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Augment/Rune1")));

            // Armour structural parts (single-part items worn on body parts)
            _parts.Add(CreateDefaultPart(
                id: "armour_chestplate",
                name: "Chestplate",
                category: PartCategory.Structural,
                width: 0.85,
                height: 0.88,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.45,
                thickness: 4.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Steel")));

            _parts.Add(CreateDefaultPart(
                id: "armour_helmet",
                name: "Helmet",
                category: PartCategory.Structural,
                width: 0.34,
                height: 0.35,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.33,
                thickness: 3.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Iron")));

            _parts.Add(CreateDefaultPart(
                id: "armour_pauldron",
                name: "Pauldron",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.48,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Bronze")));

            _parts.Add(CreateDefaultPart(
                id: "armour_gauntlet",
                name: "Gauntlet",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.43,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Iron")));

            _parts.Add(CreateDefaultPart(
                id: "armour_greave",
                name: "Greave",
                category: PartCategory.Structural,
                width: 0.21,
                height: 0.60,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.21,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Tin")));

            _parts.Add(CreateDefaultPart(
                id: "armour_boot",
                name: "Boot",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.11,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.40,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));

            // Cloth / leather armour (layer-specific parts; MGCB Structural/Cloth or Leather)
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_chestplate",
                name: "Cloth chest wrap",
                category: PartCategory.Structural,
                width: 0.85,
                height: 0.88,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.45,
                thickness: 4.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_helmet",
                name: "Cloth hood",
                category: PartCategory.Structural,
                width: 0.34,
                height: 0.35,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.33,
                thickness: 3.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_pauldron",
                name: "Cloth shoulder wrap",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.48,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_gauntlet",
                name: "Cloth bracers",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.43,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_greave",
                name: "Cloth leg wraps",
                category: PartCategory.Structural,
                width: 0.21,
                height: 0.60,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.21,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_boot",
                name: "Cloth foot wraps",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.11,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.40,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_mantle",
                name: "Cloth mantle",
                category: PartCategory.Structural,
                width: 0.24,
                height: 0.40,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.15,
                thickness: 1.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_greave_lower",
                name: "Cloth shin wraps",
                category: PartCategory.Structural,
                width: 0.19,
                height: 0.55,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.19,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_hand_wrap",
                name: "Cloth hand wrap",
                category: PartCategory.Structural,
                width: 0.14,
                height: 0.20,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.12,
                thickness: 1.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));
            _parts.Add(CreateDefaultPart(
                id: "armour_cloth_finger_wrap",
                name: "Cloth finger wrap",
                category: PartCategory.Structural,
                width: 0.05,
                height: 0.07,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.05,
                thickness: 0.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Cloth")));

            _parts.Add(CreateDefaultPart(
                id: "armour_leather_chestplate",
                name: "Leather jerkin",
                category: PartCategory.Structural,
                width: 0.85,
                height: 0.88,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.45,
                thickness: 4.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_helmet",
                name: "Leather cap",
                category: PartCategory.Structural,
                width: 0.34,
                height: 0.35,
                majorAnchors: 0,
                augmentAnchors: 1,
                depth: 0.33,
                thickness: 3.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_pauldron",
                name: "Leather spaulders",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.48,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_gauntlet",
                name: "Leather gloves",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.43,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.18,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_greave",
                name: "Leather chausses",
                category: PartCategory.Structural,
                width: 0.21,
                height: 0.60,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.21,
                thickness: 2.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_boot",
                name: "Leather boots",
                category: PartCategory.Structural,
                width: 0.18,
                height: 0.11,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.40,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_mantle",
                name: "Leather mantle",
                category: PartCategory.Structural,
                width: 0.24,
                height: 0.40,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.15,
                thickness: 1.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_greave_lower",
                name: "Leather greaves (lower)",
                category: PartCategory.Structural,
                width: 0.19,
                height: 0.55,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.19,
                thickness: 2.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_hand_wrap",
                name: "Leather hand wrap",
                category: PartCategory.Structural,
                width: 0.14,
                height: 0.20,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.12,
                thickness: 1.0,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
            _parts.Add(CreateDefaultPart(
                id: "armour_leather_finger_wrap",
                name: "Leather finger wrap",
                category: PartCategory.Structural,
                width: 0.05,
                height: 0.07,
                majorAnchors: 0,
                augmentAnchors: 0,
                depth: 0.05,
                thickness: 0.5,
                structuralAssemblyRole: StructuralAssemblyRole.WearableArmour,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Leather")));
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
            StructuralAssemblyRole structuralAssemblyRole,
            FinishingAssemblyRole finishingAssemblyRole,
            double depth = 1.0,
            WeaponType combatDamageType = WeaponType.Blunt,
            double contactWeight = 0.2,
            double thickness = 0.0,
            SpriteRef? defaultSprite = null)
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
                DefaultSprite: defaultSprite,
                AllowedMaterialCategories: allowedCategories,
                StructuralAssemblyRole: structuralAssemblyRole,
                FinishingAssemblyRole: finishingAssemblyRole,
                CombatDamageType: combatDamageType,
                ContactWeight: contactWeight,
                Thickness: thickness);
        }
    }
}
