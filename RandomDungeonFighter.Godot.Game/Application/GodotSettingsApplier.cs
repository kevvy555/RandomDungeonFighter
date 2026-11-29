using Godot;
using RandomDungeonFighter.CoreGameEngine.Models;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Applies existing display/audio preferences at the engine boundary.</summary>
public static class GodotSettingsApplier
{
    public static void Apply(Window window, GameSettings settings)
    {
        window.Mode = settings.DungeonFullscreen ? Window.ModeEnum.Fullscreen : Window.ModeEnum.Windowed;
        if (!settings.DungeonFullscreen && settings.DisplayWidth is > 0 && settings.DisplayHeight is > 0)
            window.Size = new Vector2I(settings.DisplayWidth.Value, settings.DisplayHeight.Value);
        DisplayServer.WindowSetVsyncMode(settings.VSync
            ? DisplayServer.VSyncMode.Enabled : DisplayServer.VSyncMode.Disabled);
        var master = AudioServer.GetBusIndex("Master");
        if (master >= 0)
        {
            ApplyVolume(master, settings.MasterVolume);
            AudioServer.SetBusMute(master, settings.AudioMuted);
        }
        ApplyVolume(GetOrCreateBus("Music"), settings.MusicVolume);
        ApplyVolume(GetOrCreateBus("Effects"), settings.EffectsVolume);
    }

    private static int GetOrCreateBus(string name)
    {
        var index = AudioServer.GetBusIndex(name);
        if (index >= 0) return index;
        AudioServer.AddBus();
        index = AudioServer.BusCount - 1;
        AudioServer.SetBusName(index, name);
        AudioServer.SetBusSend(index, "Master");
        return index;
    }

    private static void ApplyVolume(int index, float volume)
    {
        var linear = float.IsFinite(volume) ? Math.Clamp(volume, 0, 1) : 0;
        AudioServer.SetBusVolumeDb(index, linear == 0 ? -80 : Mathf.LinearToDb(linear));
    }
}
