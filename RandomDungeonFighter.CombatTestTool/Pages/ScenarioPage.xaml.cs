using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Creatures;
using RandomDungeonFighter.CoreGameEngine.Creatures.Characters;
using RandomDungeonFighter.CoreGameEngine.Creatures.Monsters;

namespace RandomDungeonFighter.CombatTestTool.Pages;

public sealed partial class ScenarioPage : Page
{
    public ScenarioPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        PopulateComboBoxes();
        LoadFromSession();
    }

    private void PopulateComboBoxes()
    {
        var defs = App.Definitions;
        foreach (var species in defs.GetSpeciesIds())
        {
            PlayerSpeciesBox.Items.Add(species);
            MonsterSpeciesBox.Items.Add(species);
        }

        foreach (var mat in defs.GetMaterialIds())
        {
            PlayerWeaponMaterialBox.Items.Add(mat);
            MonsterWeaponMaterialBox.Items.Add(mat);
        }

        foreach (var archetype in defs.GetWeaponArchetypes())
        {
            PlayerWeaponArchetypeBox.Items.Add(archetype);
            MonsterWeaponArchetypeBox.Items.Add(archetype);
        }

        foreach (CombatAttackMode mode in Enum.GetValues<CombatAttackMode>())
            AttackModeBox.Items.Add(mode.ToString());

        foreach (CombatStopCondition stop in Enum.GetValues<CombatStopCondition>())
            StopConditionBox.Items.Add(stop.ToString());

        PlayerSpeciesBox.SelectedIndex = 0;
        MonsterSpeciesBox.SelectedIndex = MonsterSpeciesBox.Items.Count > 1 ? 1 : 0;
        PlayerWeaponMaterialBox.SelectedIndex = 0;
        MonsterWeaponMaterialBox.SelectedIndex = 0;
        PlayerWeaponArchetypeBox.SelectedIndex = 0;
        MonsterWeaponArchetypeBox.SelectedIndex = 0;
        AttackModeBox.SelectedIndex = (int)CombatAttackMode.Both;
        StopConditionBox.SelectedIndex = (int)CombatStopCondition.FirstDeath;
    }

    private void LoadFromSession()
    {
        var s = App.Session.Scenario;
        ScenarioNameBox.Text = s.Name;
        ScenarioNotesBox.Text = s.Notes;
        SeedBox.Value = s.Seed;
        MaxRoundsBox.Value = s.MaxRounds;
        AttackModeBox.SelectedIndex = (int)s.AttackMode;
        StopConditionBox.SelectedIndex = (int)s.StopCondition;
        InterActionDelayBox.Value = s.ResolvedTimeSettings.InterActionDelaySeconds;

        PlayerNameBox.Text = s.PlayerBlueprint.PlayerDisplayName;
        PlayerStrengthBox.Value = s.PlayerBlueprint.Strength;
        PlayerDexterityBox.Value = s.PlayerBlueprint.Dexterity;
        PlayerIntelligenceBox.Value = s.PlayerBlueprint.Intelligence;

        MonsterStrengthBox.Value = s.MonsterBlueprint.Strength;
        MonsterDexterityBox.Value = s.MonsterBlueprint.Dexterity;

        UpdateSummaries();
    }

    private CombatScenario BuildScenarioFromUi()
    {
        var playerBp = App.Session.Scenario.PlayerBlueprint with
        {
            Kind = CharacterKind.Player,
            PlayerDisplayName = PlayerNameBox.Text,
            SpeciesId = PlayerSpeciesBox.SelectedItem?.ToString() ?? "human",
            Strength = PlayerStrengthBox.Value,
            Dexterity = PlayerDexterityBox.Value,
            Intelligence = PlayerIntelligenceBox.Value,
            WeaponMode = CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName = PlayerWeaponArchetypeBox.SelectedItem?.ToString() ?? "Short Sword",
            WeaponMaterialId = PlayerWeaponMaterialBox.SelectedItem?.ToString() ?? "mat_iron",
            ArmourMode = CreatureArmourEquipmentMode.ArenaLayered,
            ArenaArmour = ArenaArmourConfig.FullPlate
        };

        var monsterBp = App.Session.Scenario.MonsterBlueprint with
        {
            Kind = CharacterKind.Monster,
            SpeciesId = MonsterSpeciesBox.SelectedItem?.ToString() ?? "orc",
            Strength = MonsterStrengthBox.Value,
            Dexterity = MonsterDexterityBox.Value,
            WeaponMode = CreatureWeaponEquipmentMode.Catalog,
            WeaponArchetypeDisplayName = MonsterWeaponArchetypeBox.SelectedItem?.ToString() ?? "Short Sword",
            WeaponMaterialId = MonsterWeaponMaterialBox.SelectedItem?.ToString() ?? "mat_iron",
            ArmourMode = CreatureArmourEquipmentMode.ArenaLayered,
            ArenaArmour = ArenaArmourConfig.LeatherSuit,
            MonsterTier = MonsterTier.Normal
        };

        return new CombatScenario(
            Name: ScenarioNameBox.Text,
            Notes: ScenarioNotesBox.Text,
            Seed: (int)SeedBox.Value,
            MaxRounds: (int)MaxRoundsBox.Value,
            AttackMode: (CombatAttackMode)AttackModeBox.SelectedIndex,
            StopCondition: (CombatStopCondition)StopConditionBox.SelectedIndex,
            TimeSettings: new CombatTimeSettings(InterActionDelaySeconds: InterActionDelayBox.Value),
            PlayerBlueprint: playerBp,
            MonsterBlueprint: monsterBp);
    }

    private void UpdateSummaries()
    {
        PlayerSummaryText.Text =
            $"Species: {PlayerSpeciesBox.SelectedItem}, Weapon: {PlayerWeaponArchetypeBox.SelectedItem} ({PlayerWeaponMaterialBox.SelectedItem}), Armour: Full plate preset";
        MonsterSummaryText.Text =
            $"Species: {MonsterSpeciesBox.SelectedItem}, Weapon: {MonsterWeaponArchetypeBox.SelectedItem} ({MonsterWeaponMaterialBox.SelectedItem}), Armour: Leather suit preset";
    }

    private void BeginButton_Click(object sender, RoutedEventArgs e)
    {
        App.Session.Scenario = BuildScenarioFromUi();
        App.Session.ResetSimulation();
        App.Session.BeginSimulation(App.Definitions);
        StatusText.Text = "Scenario saved. Switch to Run to execute.";
        UpdateSummaries();
    }

    private void SavePresetButton_Click(object sender, RoutedEventArgs e)
    {
        App.Session.Scenario = BuildScenarioFromUi();
        var storage = new CombatScenarioPresetStorage();
        storage.Save(new CombatScenarioPreset
        {
            PresetName = App.Session.Scenario.Name,
            Scenario = App.Session.Scenario
        });
        StatusText.Text = "Preset saved.";
    }

    private void LoadPresetButton_Click(object sender, RoutedEventArgs e)
    {
        var files = new CombatScenarioPresetStorage().ListPresetFileNames();
        if (files.Count == 0)
        {
            StatusText.Text = "No presets found.";
            return;
        }

        var preset = new CombatScenarioPresetStorage().Load(files[^1]);
        App.Session.Scenario = preset.Scenario;
        LoadFromSession();
        StatusText.Text = $"Loaded preset: {preset.PresetName}";
    }
}
