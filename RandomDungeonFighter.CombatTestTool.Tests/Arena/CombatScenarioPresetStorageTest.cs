using RandomDungeonFighter.CoreGameEngine.Arena;

namespace RandomDungeonFighter.CombatTestTool.Tests;

[TestFixture]
public sealed class CombatScenarioPresetStorageTest
{
    [Test]
    public void Save_and_load_preset_round_trip()
    {
        var dir = Path.Combine(Path.GetTempPath(), "RDF_CombatTest_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(dir);

        try
        {
            var originalRoot = CombatTestToolPaths.ToolRootDirectory;
            typeof(CombatTestToolPaths).GetField("ToolFolderName", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);

            var scenario = CombatScenario.CreateDefault(55) with { Name = "PresetTest" };
            var preset = new CombatScenarioPreset { PresetName = "PresetTest", Scenario = scenario };

            var storage = new CombatScenarioPresetStorage();
            storage.Save(preset, "test_preset.json");

            var files = storage.ListPresetFileNames();
            Assert.That(files, Is.Not.Empty);

            var loaded = storage.Load(files[0]);
            Assert.That(loaded.Scenario.Seed, Is.EqualTo(55));
            Assert.That(loaded.Scenario.Name, Is.EqualTo("PresetTest"));
        }
        finally
        {
            if (Directory.Exists(dir))
                Directory.Delete(dir, recursive: true);
        }
    }
}
