using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using RandomDungeonFighter.CoreGameEngine.Arena;

namespace RandomDungeonFighter.CombatTestTool.Pages;

public sealed partial class ResultsPage : Page
{
    public ResultsPage()
    {
        InitializeComponent();
        Loaded += (_, _) => Refresh();
    }

    private void Refresh()
    {
        var report = App.Session.LastReport;
        if (report is null)
        {
            OverviewText.Text = "No completed run. Execute a simulation from Run page.";
            return;
        }

        var s = report.Summary;
        OverviewText.Text =
            $"Winner: {s.WinnerState}\nTermination: {s.TerminationReason}\nRounds: {s.TotalRounds} | Actions: {s.TotalActions}\nHits: {s.TotalHits} | Misses: {s.TotalMisses} | Severances: {s.TotalSeverances}\nLethal events: {s.TotalLethalEvents}\nSim time: {s.TotalSimulatedTime:F1}s";

        RoundsList.ItemsSource = report.Rounds.Select(r =>
            $"Round {r.RoundNumber}: {r.Actions.Count} actions, {r.SimulationTimeAtStart:F1}-{r.SimulationTimeAtEnd:F1}s");

        WoundsList.ItemsSource = report.Rounds
            .SelectMany(r => r.Actions)
            .Where(a => a.WoundEvent is not null)
            .Select(a => $"{a.ActorRole} hit {a.WoundEvent!.BodyPart}: {a.WoundEvent.AppliedWoundType}");

        WeaponsList.ItemsSource = report.Rounds
            .SelectMany(r => r.Actions)
            .Where(a => a.WeaponWear is not null)
            .Select(a => $"R{a.RoundNumber} {a.ActorRole}: {a.WeaponWear!.ConditionBefore:P0} -> {a.WeaponWear.ConditionAfter:P0}");

        ArmourList.ItemsSource = report.Rounds
            .SelectMany(r => r.Actions)
            .SelectMany(a => a.ArmourImpacts)
            .Select(i => $"{i.ArmourItemId} destroyed={i.Destroyed} mat={i.MaterialId}");

        RawJsonBox.Text = CombatTestReportExporter.Serialize(report);
    }
}
