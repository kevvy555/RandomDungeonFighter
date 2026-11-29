using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CoreGameEngine.Arena;
using RandomDungeonFighter.CoreGameEngine.Combat;

namespace RandomDungeonFighter.CombatTestTool.Pages;

public sealed partial class RunPage : Page
{
    private List<CombatTestActionRecord> _allActions = new();

    public RunPage()
    {
        InitializeComponent();
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        OutcomeFilterBox.Items.Add("All");
        foreach (MeleeStrikeOutcomeKind kind in Enum.GetValues<MeleeStrikeOutcomeKind>())
            OutcomeFilterBox.Items.Add(kind.ToString());
        OutcomeFilterBox.SelectedIndex = 0;

        if (App.Session.Runner is not null)
            App.Session.Runner.SimulationUpdated += OnSimulationUpdated;

        RefreshUi();
    }

    private void OnSimulationUpdated() =>
        DispatcherQueue.TryEnqueue(RefreshUi);

    private void StepRoundButton_Click(object sender, RoutedEventArgs e)
    {
        EnsureRunner();
        App.Session.Runner!.StepRound();
        if (App.Session.Runner.State == CombatSimulationState.Completed)
            App.Session.CompleteSimulation();
        RefreshUi();
    }

    private async void RunFullButton_Click(object sender, RoutedEventArgs e)
    {
        EnsureRunner();
        RunFullButton.IsEnabled = false;
        await Task.Run(() => App.Session.Runner!.RunToCompletion());
        App.Session.CompleteSimulation();
        RunFullButton.IsEnabled = true;
        RefreshUi();
    }

    private void StopButton_Click(object sender, RoutedEventArgs e)
    {
        App.Session.Runner?.Cancel();
        App.Session.CompleteSimulation();
        RefreshUi();
    }

    private void ExportButton_Click(object sender, RoutedEventArgs e)
    {
        var report = App.Session.LastReport ?? App.Session.Runner?.BuildReport();
        if (report is null)
            return;

        var path = CombatTestReportExporter.BuildDefaultReportPath(report.Scenario);
        CombatTestReportExporter.ExportToFile(report, path);
        RunStatusStrip.Text = $"Report exported: {path}";
    }

    private void EnsureRunner()
    {
        if (App.Session.Runner is not null)
            return;
        App.Session.BeginSimulation(App.Definitions);
    }

    private void RefreshUi()
    {
        var runner = App.Session.Runner;
        if (runner is null)
        {
            RunStatusStrip.Text = "No active simulation. Configure a scenario first.";
            return;
        }

        _allActions = runner.Rounds.SelectMany(r => r.Actions).ToList();
        ApplyFilter();

        if (runner.Player is not null)
        {
            var ps = CombatantSnapshotBuilder.FromPlayer(runner.Player, App.Session.Bootstrap!.ItemStorage);
            PlayerStatusText.Text = FormatStatus(ps);
        }

        if (runner.Monster is not null)
        {
            var ms = CombatantSnapshotBuilder.FromMonster(runner.Monster, App.Session.Bootstrap!.ItemStorage);
            MonsterStatusText.Text = FormatStatus(ms);
        }

        RunStatusStrip.Text =
            $"Round {runner.CurrentRound} | Actions {runner.TotalActions} | Time {runner.SimulationTimeSeconds:F1}s | State {runner.State} | {runner.TerminationReason}";
    }

    private static string FormatStatus(CombatantSnapshot s) =>
        $"{s.DisplayName}\nBlood: {s.BloodRatio:P0} | Bleed: {s.TotalBleedRate:F2} L/s\nStamina: {s.StaminaCurrent:F0}/{s.StaminaMax:F0}\nWeapon: {s.WeaponSummary} ({s.WeaponCondition:P0})\nArmour: {s.ArmourSummary}\nAlive: {s.IsAlive}";

    private void ApplyFilter()
    {
        var filter = OutcomeFilterBox.SelectedItem?.ToString();
        var filtered = filter is null or "All"
            ? _allActions
            : _allActions.Where(a => a.OutcomeType.ToString() == filter).ToList();

        ActionLogList.ItemsSource = filtered.Select(a =>
            $"R{a.RoundNumber}.{a.ActionOrder} {a.ActorRole}->{a.DefenderRole} {a.OutcomeType} dmg={a.HitOutcome?.DamageAfterArmour:F1}");
    }

    private void FilterChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void ActionLogList_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ActionLogList.SelectedIndex < 0)
            return;

        var filter = OutcomeFilterBox.SelectedItem?.ToString();
        var filtered = filter is null or "All"
            ? _allActions
            : _allActions.Where(a => a.OutcomeType.ToString() == filter).ToList();

        if (ActionLogList.SelectedIndex >= filtered.Count)
            return;

        var action = filtered[ActionLogList.SelectedIndex];
        ActionDetailText.Text =
            $"Outcome: {action.OutcomeType}\nSkip: {action.SkipReason}\nHit part: {action.HitOutcome?.HitBodyPart}\nWound: {action.HitOutcome?.WoundSeverity}\nWeapon wear: {action.WeaponWear?.ConditionBefore:P0} -> {action.WeaponWear?.ConditionAfter:P0}";
    }
}
