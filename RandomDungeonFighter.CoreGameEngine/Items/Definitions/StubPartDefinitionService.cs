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

            if (_parts.Count == 0)
            {
                _parts.Clear();
                InitializeSampleParts();
                Persist();
            }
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

            _parts.Add(CreateDefaultPart(
                id: "struct_grip_dagger",
                name: "Dagger Grip",
                category: PartCategory.Structural,
                width: 12,
                height: 35,
                majorAnchors: 1,
                augmentAnchors: 0,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.25,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/AshWood")));

            _parts.Add(CreateDefaultPart(
                id: "struct_haft_small",
                name: "Small Haft",
                category: PartCategory.Structural,
                width: 12,
                height: 80,
                majorAnchors: 2,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.22,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/OakWood")));

            _parts.Add(CreateDefaultPart(
                id: "struct_haft_medium",
                name: "Medium Haft",
                category: PartCategory.Structural,
                width: 14,
                height: 140,
                majorAnchors: 2,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.2,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/OakWood")));

            _parts.Add(CreateDefaultPart(
                id: "struct_haft_great",
                name: "Great Haft",
                category: PartCategory.Structural,
                width: 16,
                height: 260,
                majorAnchors: 2,
                augmentAnchors: 3,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.18,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Yew")));

            _parts.Add(CreateDefaultPart(
                id: "struct_staff",
                name: "Staff",
                category: PartCategory.Structural,
                width: 10,
                height: 300,
                majorAnchors: 2,
                augmentAnchors: 2,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.2,
                structuralAssemblyRole: StructuralAssemblyRole.WeaponFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Yew")));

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

            _parts.Add(CreateDefaultPart(
                id: "finish_blade_dagger",
                name: "Dagger Blade",
                category: PartCategory.Finishing,
                width: 18,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/SwordBlade2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_blade_great",
                name: "Greatsword Blade",
                category: PartCategory.Finishing,
                width: 45,
                height: 220,
                majorAnchors: 1,
                augmentAnchors: 3,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/SwordBlade6")));

            _parts.Add(CreateDefaultPart(
                id: "finish_axe_small",
                name: "Small Axe Head",
                category: PartCategory.Finishing,
                width: 35,
                height: 40,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead")));

            _parts.Add(CreateDefaultPart(
                id: "finish_axe_large",
                name: "Large Axe Head",
                category: PartCategory.Finishing,
                width: 70,
                height: 80,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Slashing,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead")));

            _parts.Add(CreateDefaultPart(
                id: "finish_mace_small",
                name: "Small Mace Head",
                category: PartCategory.Finishing,
                width: 25,
                height: 25,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead3")));

            _parts.Add(CreateDefaultPart(
                id: "finish_mace_large",
                name: "Large Mace Head",
                category: PartCategory.Finishing,
                width: 55,
                height: 55,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead3")));

            _parts.Add(CreateDefaultPart(
                id: "finish_hammer_small",
                name: "Small Hammer Head",
                category: PartCategory.Finishing,
                width: 30,
                height: 25,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_hammer_large",
                name: "Large Hammer Head",
                category: PartCategory.Finishing,
                width: 60,
                height: 50,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead2")));

            _parts.Add(CreateDefaultPart(
                id: "finish_flail_head",
                name: "Flail Head",
                category: PartCategory.Finishing,
                width: 35,
                height: 35,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Blunt,
                contactWeight: 0.85,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/AxeHead3")));

            _parts.Add(CreateDefaultPart(
                id: "finish_pick_head",
                name: "War Pick Head",
                category: PartCategory.Finishing,
                width: 15,
                height: 55,
                majorAnchors: 1,
                augmentAnchors: 1,
                combatDamageType: WeaponType.Piercing,
                contactWeight: 0.9,
                structuralAssemblyRole: StructuralAssemblyRole.Unspecified,
                finishingAssemblyRole: FinishingAssemblyRole.WeaponStriking,
                defaultSprite: new SpriteRef("Images/Items/Parts/Finishing/Spearhead2")));

            // Container parts
            _parts.Add(CreateDefaultPart(
                id: "container_pouch",
                name: "Small Pouch",
                category: PartCategory.Structural,
                width: 0.15,
                height: 0.10,
                depth: 0.05,
                majorAnchors: 0,
                augmentAnchors: 0,
                structuralAssemblyRole: StructuralAssemblyRole.ContainerFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                compartmentMaxVolume: 2.0,
                compartmentMaxWeight: 3.0,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/OakWood")));

            _parts.Add(CreateDefaultPart(
                id: "container_bag",
                name: "Leather Bag",
                category: PartCategory.Structural,
                width: 0.25,
                height: 0.30,
                depth: 0.15,
                majorAnchors: 0,
                augmentAnchors: 0,
                structuralAssemblyRole: StructuralAssemblyRole.ContainerFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                compartmentMaxVolume: 10.0,
                compartmentMaxWeight: 15.0,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/AshWood")));

            _parts.Add(CreateDefaultPart(
                id: "container_sack",
                name: "Large Sack",
                category: PartCategory.Structural,
                width: 0.35,
                height: 0.50,
                depth: 0.25,
                majorAnchors: 0,
                augmentAnchors: 0,
                structuralAssemblyRole: StructuralAssemblyRole.ContainerFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                compartmentMaxVolume: 30.0,
                compartmentMaxWeight: 40.0,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/OakWood")));

            _parts.Add(CreateDefaultPart(
                id: "container_backpack",
                name: "Backpack",
                category: PartCategory.Structural,
                width: 0.30,
                height: 0.45,
                depth: 0.20,
                majorAnchors: 0,
                augmentAnchors: 0,
                structuralAssemblyRole: StructuralAssemblyRole.ContainerFrame,
                finishingAssemblyRole: FinishingAssemblyRole.Unspecified,
                compartmentMaxVolume: 25.0,
                compartmentMaxWeight: 30.0,
                defaultSprite: new SpriteRef("Images/Items/Parts/Structural/Yew")));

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

            _parts.Add(CreateDefaultPart(
                id: "armour_mantle",
                name: "Mantle",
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
                id: "armour_greave_lower",
                name: "Greave (Lower)",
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
                id: "armour_hand_wrap",
                name: "Hand Wrap",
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
                id: "armour_finger_wrap",
                name: "Finger Wrap",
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
            double? compartmentMaxVolume = null,
            double? compartmentMaxWeight = null,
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
                Thickness: thickness,
                CompartmentMaxVolume: compartmentMaxVolume,
                CompartmentMaxWeight: compartmentMaxWeight);
        }
    }
}
