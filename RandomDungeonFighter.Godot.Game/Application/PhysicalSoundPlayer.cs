using Godot;
using RandomDungeonFighter.CoreGameEngine.Sound;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Godot playback of existing offline WAV variants. The authoritative
/// gameplay event is emitted once in Core. Master/effects/mute are existing buses.</summary>
public sealed class PhysicalSoundPlayer
{
    private readonly Dictionary<GameSoundId,AudioStreamWav[]> _sounds=new();
    private readonly Dictionary<GameSoundId,double> _last=new();
    private readonly List<(AudioStreamPlayer3D Player,SpatialCoordinate Position)> _spatial=new();
    private readonly List<AudioStreamPlayer> _local=new();
    private readonly Random _random=new();
    private double _time;
    public PhysicalSoundPlayer(string path)
    {
        PackagedGameResources.RequireSounds(path);
        foreach(var id in Enum.GetValues<GameSoundId>())
            _sounds.Add(id,PackagedGameResources.ForSound(id).Select(file=>
                AudioStreamWav.LoadFromFile(Path.Combine(path,file))??
                throw new InvalidDataException($"Cannot decode sound: {file}")).ToArray());
    }

    public void Advance(double seconds,RenderCoordinateMapper mapper)
    {
        _time+=Math.Max(0,seconds);
        foreach(var entry in _spatial.ToArray())
        {
            if(!GodotObject.IsInstanceValid(entry.Player)){_spatial.Remove(entry);continue;}
            entry.Player.Position=mapper.ToRender(entry.Position);
        }
        _local.RemoveAll(p=>!GodotObject.IsInstanceValid(p));
    }

    public void Play(PhysicalSoundCue cue,Node3D root,RenderCoordinateMapper mapper,SpatialCoordinate listener)
    {
        if(_last.TryGetValue(cue.Id,out var previous)&&_time-previous<.08)return;
        if(cue.Position is { } position)
        {
            if(!position.IsValid)return;
            var offset=SpatialCoordinateMath.RelativeTo(position,listener,mapper.SegmentSize);
            if(offset.X*offset.X+offset.Y*offset.Y+offset.Z*offset.Z>144)return;
        }
        var variants=_sounds[cue.Id];var stream=variants[_random.Next(variants.Length)];
        if(cue.Position is { } source)
        {
            var player=new AudioStreamPlayer3D{Stream=stream,Bus="Effects",MaxDistance=12*mapper.UnitsPerTile,
                UnitSize=mapper.UnitsPerTile,Position=mapper.ToRender(source)};
            root.AddChild(player);_spatial.Add((player,source));
            player.Finished+=()=>{_spatial.RemoveAll(e=>e.Player==player);player.QueueFree();};
            player.Play();
        }
        else
        {
            var player=new AudioStreamPlayer{Stream=stream,Bus="Effects"};
            root.AddChild(player);_local.Add(player);
            player.Finished+=()=>{_local.Remove(player);player.QueueFree();};
            player.Play();
        }
        _last[cue.Id]=_time;
    }

    public void StopAll()
    {
        foreach(var entry in _spatial)
            if(GodotObject.IsInstanceValid(entry.Player)){entry.Player.Stop();entry.Player.QueueFree();}
        foreach(var player in _local)
            if(GodotObject.IsInstanceValid(player)){player.Stop();player.QueueFree();}
        _spatial.Clear();_local.Clear();_last.Clear();
    }
}
