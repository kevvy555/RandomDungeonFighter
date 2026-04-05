using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using RandomDungeonFighter.CoreGameEngine.Items.Common;
using RandomDungeonFighter.CoreGameEngine.Items.Definitions;
using RandomDungeonFighter.CoreGameEngine.Items.Instances;
using RandomDungeonFighter.CoreGameEngine.Items.Persistence.Mapping;
using RandomDungeonFighter.CoreGameEngine.Models;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.CoreGameEngine.Physical.Species;
using RandomDungeonFighter.CoreGameEngine.Services;
using RandomDungeonFighter.CoreGameEngine.Storage;
using RandomDungeonFighter.CoreGameEngine.WorldObjects;

namespace RandomDungeonFighter.CoreGameEngine.Gameplay;

public readonly record struct CharacterDraft(string Name, CharacterRace Race, CharacterClass Class);

public sealed class CharacterSelectionController
{
    private readonly ICharacterStore _characterStore;
    private readonly CharacterService _characterService;
    private readonly IDefinitionStore _definitionStore;
    private readonly SpeciesDefinitionStore _speciesStore;
    private readonly SpeciesBodyGenerator _bodyGenerator = new();

    private readonly List<Character> _characters = new();
    private Character? _selectedCharacter;

    public CharacterSelectionController(ICharacterStore characterStore, CharacterService characterService, IDefinitionStore definitionStore, SpeciesDefinitionStore speciesStore)
    {
        _characterStore = characterStore;
        _characterService = characterService;
        _definitionStore = definitionStore;
        _speciesStore = speciesStore;
    }

    public IReadOnlyList<Character> Characters => _characters;
    public CharacterSelectionMode Mode { get; private set; } = CharacterSelectionMode.Neutral;
    public int SelectedCharacterIndex { get; private set; } = -1;
    public Character? SelectedCharacter => _selectedCharacter;
    public Character? CurrentCharacter => _characterService.GetCurrentCharacter();

    public CharacterDraft DefaultDraft => new("", CharacterRace.Human, CharacterClass.Warrior);

    public async Task LoadCharactersAsync()
    {
        try
        {
            await _characterService.ItemStorage.LoadAsync();

            var doc = await _characterStore.GetAsync();
            _characters.Clear();
            if (doc.Characters is not null)
                _characters.AddRange(doc.Characters.Select(dto => dto.ToDomain()));
            System.Diagnostics.Debug.WriteLine($"Loaded {_characters.Count} characters");

            HydrateInventories();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error loading characters: {ex.Message}");
            _characters.Clear();
        }
    }

    /// <summary>
    /// Rebuilds each character's in-memory Inventory from persisted items
    /// that have a matching OwnerCharacterId.
    /// </summary>
    private void HydrateInventories()
    {
        var itemStorage = _characterService.ItemStorage;
        foreach (var character in _characters)
        {
            var ownedItems = itemStorage.GetItemsForCharacter(character.Id);
            foreach (var item in ownedItems)
                character.Inventory.Add(item.ItemId);

            if (ownedItems.Count > 0)
                System.Diagnostics.Debug.WriteLine($"Hydrated {ownedItems.Count} inventory items for {character.Name}");
        }
    }

    public CharacterDraft CreateNewCharacter()
    {
        _selectedCharacter = null;
        SelectedCharacterIndex = -1;
        Mode = CharacterSelectionMode.Create;
        return DefaultDraft;
    }

    public CharacterDraft SelectCharacter(int index)
    {
        if (index < 0 || index >= _characters.Count)
        {
            System.Diagnostics.Debug.WriteLine($"SelectCharacter: Invalid index {index}");
            return DefaultDraft;
        }

        SelectedCharacterIndex = index;
        _selectedCharacter = _characters[index];
        Mode = CharacterSelectionMode.Edit;

        return new CharacterDraft(_selectedCharacter.Name, _selectedCharacter.Race, _selectedCharacter.Class);
    }

    public async Task<bool> CreateCharacterAsync(string name, CharacterRace race, CharacterClass charClass, bool startWithMaterials = false)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            System.Diagnostics.Debug.WriteLine("Cannot create character - name is empty");
            return false;
        }

        var rng = new Random();
        var maxHealth = rng.Next(800, 1001);

        var newChar = new Character
        {
            Id = EntityId.New(),
            Name = name.Trim(),
            Race = race,
            Class = charClass,
            Health = maxHealth,
            MaxHealth = maxHealth
        };

        // Generate body parts from species definition based on race
        GenerateBodyParts(newChar, rng);

        _characters.Add(newChar);
        System.Diagnostics.Debug.WriteLine($"Created character: {newChar.Name}");

        try
        {
            var doc = new CharactersDocument { Characters = _characters.Select(c => c.ToDto()).ToList() };
            await _characterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character saved");

            SelectCharacter(_characters.Count - 1);

            // Use SetCurrentCharacterLocal to set in-memory reference WITHOUT triggering
            // a fire-and-forget PersistCurrentCharacterIdAsync, which would load the
            // pre-seeded document from disk and later overwrite the re-save below.
            if (_selectedCharacter is not null)
                _characterService.SetCurrentCharacterLocal(_selectedCharacter);

            if (startWithMaterials)
                SeedStartingMaterials();
            SeedStartingWeapon();

            // Re-save so the seeded starting materials and starting weapon are persisted to the store.
            // Without this, GoToDungeonGame's GetAllAsync() would reload a character
            // that has no materials (since the first save happened before seeding).
            // Include CurrentCharacterId so the persisted document is fully up-to-date.
            var updatedDoc = new CharactersDocument
            {
                CurrentCharacterId = _selectedCharacter?.Id.Value,
                Characters = _characters.Select(c => c.ToDto()).ToList()
            };
            await _characterStore.SaveAsync(updatedDoc);
            System.Diagnostics.Debug.WriteLine("Character saved with starting materials and weapon");

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving character: {ex.Message}");
            _characters.RemoveAt(_characters.Count - 1);
            return false;
        }
    }

    public async Task<bool> UpdateSelectedCharacterAsync(string name, CharacterRace race, CharacterClass charClass)
    {
        if (_selectedCharacter is null)
        {
            System.Diagnostics.Debug.WriteLine("Cannot update - no character selected");
            return false;
        }

        _selectedCharacter.Name = name.Trim();
        _selectedCharacter.Race = race;
        _selectedCharacter.Class = charClass;

        System.Diagnostics.Debug.WriteLine($"Updated character: {_selectedCharacter.Name}");

        try
        {
            var doc = new CharactersDocument { Characters = _characters.Select(c => c.ToDto()).ToList() };
            await _characterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character updated and saved");
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error updating character: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> DeleteSelectedCharacterAsync()
    {
        if (_selectedCharacter is null || SelectedCharacterIndex < 0)
        {
            System.Diagnostics.Debug.WriteLine("Cannot delete - no character selected");
            return false;
        }

        if (_characters.Count <= 1)
        {
            System.Diagnostics.Debug.WriteLine("Cannot delete - last remaining character");
            return false;
        }

        System.Diagnostics.Debug.WriteLine($"Deleting character: {_selectedCharacter.Name}");

        var wasCurrent = _characterService.GetCurrentCharacter()?.Id == _selectedCharacter.Id;

        _characters.RemoveAt(SelectedCharacterIndex);
        _selectedCharacter = null;
        SelectedCharacterIndex = -1;

        try
        {
            var doc = new CharactersDocument { Characters = _characters.Select(c => c.ToDto()).ToList() };

            if (wasCurrent && _characters.Count > 0)
            {
                _characterService.SetCurrentCharacter(_characters[0]);
                doc.CurrentCharacterId = _characters[0].Id.Value;
            }
            else if (wasCurrent)
            {
                _characterService.SetCurrentCharacter(null);
                doc.CurrentCharacterId = null;
            }

            await _characterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Character deleted and saved");

            Mode = CharacterSelectionMode.Neutral;

            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error deleting character: {ex.Message}");
            return false;
        }
    }

    public void SetCurrentCharacter()
    {
        if (_selectedCharacter is null)
        {
            System.Diagnostics.Debug.WriteLine("Cannot set current - no character selected");
            return;
        }

        if (_selectedCharacter.IsDead)
        {
            System.Diagnostics.Debug.WriteLine($"Cannot set current - character '{_selectedCharacter.Name}' is dead");
            return;
        }

        _characterService.SetCurrentCharacter(_selectedCharacter);
        System.Diagnostics.Debug.WriteLine($"Set current character: {_selectedCharacter.Name}");
    }

    /// <summary>
    /// Equips the given item to the selected character's MainHand slot.
    /// If the slot is already occupied, the current item is unequipped first.
    /// Persists the change immediately.
    /// </summary>
    public async Task<bool> EquipToMainHandAsync(EntityId itemId)
    {
        if (_selectedCharacter is null)
        {
            System.Diagnostics.Debug.WriteLine("EquipToMainHand: no character selected");
            return false;
        }

        // Unequip current MainHand if occupied
        if (_selectedCharacter.Equipment.IsSlotOccupied(EquipmentSlot.MainHand))
        {
            _selectedCharacter.Equipment.Unequip(EquipmentSlot.MainHand);
            System.Diagnostics.Debug.WriteLine("EquipToMainHand: unequipped previous weapon");
        }

        var result = _selectedCharacter.Equipment.Equip(EquipmentSlot.MainHand, itemId);
        if (!result.Success)
        {
            System.Diagnostics.Debug.WriteLine($"EquipToMainHand: failed - {result.Status}");
            return false;
        }

        System.Diagnostics.Debug.WriteLine($"EquipToMainHand: equipped {itemId} to {_selectedCharacter.Name}");
        return await SaveCharactersAsync();
    }

    /// <summary>
    /// Unequips the MainHand slot of the selected character and persists the change.
    /// </summary>
    public async Task<bool> UnequipMainHandAsync()
    {
        if (_selectedCharacter is null)
        {
            System.Diagnostics.Debug.WriteLine("UnequipMainHand: no character selected");
            return false;
        }

        var result = _selectedCharacter.Equipment.Unequip(EquipmentSlot.MainHand);
        if (!result.Success)
        {
            System.Diagnostics.Debug.WriteLine($"UnequipMainHand: failed - {result.Status}");
            return false;
        }

        System.Diagnostics.Debug.WriteLine($"UnequipMainHand: unequipped from {_selectedCharacter.Name}");
        return await SaveCharactersAsync();
    }

    private async Task<bool> SaveCharactersAsync()
    {
        try
        {
            var doc = new CharactersDocument { Characters = _characters.Select(c => c.ToDto()).ToList() };
            await _characterStore.SaveAsync(doc);
            System.Diagnostics.Debug.WriteLine("Equipment change saved");
            return true;
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Error saving equipment change: {ex.Message}");
            return false;
        }
    }

    public CharacterDraft GetDraftForSelection()
    {
        return _selectedCharacter is null
            ? DefaultDraft
            : new CharacterDraft(_selectedCharacter.Name, _selectedCharacter.Race, _selectedCharacter.Class);
    }

    private void SeedStartingMaterials()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null || character.ResourceChunks.Count > 0)
            return;

        var rng = new Random();

        void Add(string id, double massKg, double purityMin = 0.4, double purityMax = 0.8)
        {
            double purity = purityMin + rng.NextDouble() * (purityMax - purityMin);
            purity = Math.Round(purity, 2);
            double yield = 0.65 + rng.NextDouble() * 0.30;
            yield = Math.Round(yield, 4);

            // Resolve density from definition; fallback to generic 2500 kg/m³
            double density = 2500.0;
            if (_definitionStore.TryGetMaterial(new DefinitionId(id), out var def) && def.BaseProps.Density > 0)
                density = def.BaseProps.Density;

            // Calculate cubic side from mass and density: volume = mass/density, side = cbrt(volume)
            var volume = massKg / density;
            var side = Math.Cbrt(volume);

            Func<DefinitionId, double> densityResolver = _ => density;
            var chunk = new ResourceChunkEntity(
                new DefinitionId(id), side, side, side, purity, yield, densityResolver);
            _characterService.AddResourceChunkToCurrentCharacter(chunk);
        }

        Add("mat_iron_ingot",      50.0);
        Add("mat_gold_ingot",      50.0);
        Add("mat_wood_oak",        50.0);
        Add("mat_slag",             1.0, purityMin: 0.10, purityMax: 0.30);
        Add("mat_coke",             1.0, purityMin: 0.10, purityMax: 0.30);
        Add("mat_crushed_granite",  1.0, purityMin: 0.10, purityMax: 0.30);
        Add("mat_crystal",          1.0, purityMin: 0.60, purityMax: 0.90);
        Add("mat_granite",          1.0, purityMin: 0.10, purityMax: 0.30);
        Add("mat_iron_ore",        30.0);
        Add("mat_gold_ore",        30.0);

        System.Diagnostics.Debug.WriteLine($"SeedStartingMaterials: Seeded starting inventory for '{character.Name}'.");
    }

    private void SeedStartingWeapon()
    {
        var character = _characterService.GetCurrentCharacter();
        if (character == null || character.Equipment.IsSlotOccupied(EquipmentSlot.MainHand))
            return;

        var structDefId = new DefinitionId("struct_handle");
        var finishDefId = new DefinitionId("finish_blade_short");
        var materialId  = new DefinitionId("mat_iron");

        if (!_definitionStore.TryGetPart(structDefId, out var structDef) ||
            !_definitionStore.TryGetPart(finishDefId, out var finishDef))
        {
            System.Diagnostics.Debug.WriteLine("SeedStartingWeapon: part definitions not found — skipping.");
            return;
        }

        // Structural root part (the handle)
        var rootPartId = EntityId.New();
        var rootPart = new ItemPartComponent(
            rootPartId,
            structDefId,
            materialId,
            mq: 60,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, 0, 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: structDef.DefaultWidth,
            height: structDef.DefaultHeight,
            depth: structDef.DefaultDepth);

        // Finishing part (the blade), positioned above the handle
        var finishPartId = EntityId.New();
        var finishPart = new ItemPartComponent(
            finishPartId,
            finishDefId,
            materialId,
            mq: 60,
            aq: 50,
            Transform3D.From2D(new Transform2D(0, -(structDef.DefaultHeight * 0.5 + finishDef.DefaultHeight * 0.3), 0, 1, 1)),
            new DurabilityState(1.0),
            new InstabilityState(0),
            width: finishDef.DefaultWidth,
            height: finishDef.DefaultHeight,
            depth: finishDef.DefaultDepth);

        // Find the first Major anchor on the structural part to attach the blade
        string? anchorSlot = null;
        foreach (var anchor in structDef.Anchors)
        {
            if (anchor.Kind == AnchorKind.Major)
            {
                anchorSlot = anchor.AnchorSlotId;
                break;
            }
        }

        var itemId = EntityId.New();
        var weapon = new ItemInstance(
            new SchemaVersion(1),
            _definitionStore.DefinitionVersion,
            itemId,
            rootPartId);

        weapon.Parts[rootPartId]  = rootPart;
        weapon.Parts[finishPartId] = finishPart;
        weapon.Connections.Add(new ConnectionInstance(rootPartId, finishPartId, AnchorKind.Major, anchorSlot));
        weapon.OwnerCharacterId  = character.Id;
        weapon.LifecycleState    = ItemLifecycleState.Finalized;
        weapon.Name              = $"{finishDef.DisplayName} on {structDef.DisplayName}";

        _characterService.ItemStorage.StoreItem(weapon);
        character.Inventory.Add(weapon.ItemId);
        character.Equipment.Equip(EquipmentSlot.MainHand, weapon.ItemId);

        System.Diagnostics.Debug.WriteLine($"SeedStartingWeapon: Equipped '{weapon.Name}' for '{character.Name}'.");
    }

    /// <summary>
    /// Maps a <see cref="CharacterRace"/> to the corresponding species ID
    /// registered in <see cref="InitialSpeciesData"/>.
    /// </summary>
    private static string RaceToSpeciesId(CharacterRace race) => race switch
    {
        CharacterRace.Human => InitialSpeciesData.Human.Id,
        CharacterRace.Elf   => InitialSpeciesData.Elf.Id,
        CharacterRace.Dwarf => InitialSpeciesData.Dwarf.Id,
        _                   => InitialSpeciesData.Human.Id,
    };

    /// <summary>
    /// Generates body parts for a character from their race's species definition
    /// and initialises the blood system.
    /// </summary>
    private void GenerateBodyParts(Character character, Random rng)
    {
        var speciesId = RaceToSpeciesId(character.Race);
        if (!_speciesStore.HasSpecies(speciesId))
        {
            System.Diagnostics.Debug.WriteLine($"GenerateBodyParts: No species definition for '{speciesId}' — skipping body generation.");
            return;
        }

        var speciesDef = _speciesStore.GetSpecies(speciesId);
        character.SpeciesId = speciesId;

        Func<DefinitionId, double>? densityResolver = null;
        if (_definitionStore is not null)
            densityResolver = matId => _definitionStore.TryGetMaterial(matId, out var mat) ? mat.BaseProps.Density : 1000.0;

        var bodyParts = _bodyGenerator.Generate(speciesDef, rng.Next(), densityResolver);
        character.SetBodyParts(bodyParts);

        System.Diagnostics.Debug.WriteLine(
            $"GenerateBodyParts: Generated {bodyParts.Count} body parts for '{character.Name}' (species={speciesId}, mass={character.Mass:F1}kg, blood={character.Blood.TotalVolume:F1}mL).");
    }
}
