using RandomDungeonFighter.CoreGameEngine.Gameplay;
using RandomDungeonFighter.CoreGameEngine.Spatial;
using RandomDungeonFighter.Godot.GraphicsEngine.Spatial;

namespace RandomDungeonFighter.Godot.Game.Application;

/// <summary>Owns the derived physical presentation window for one attached canonical session.</summary>
public sealed class PhysicalWorldBinding : IDisposable
{
    private readonly GameSessionController _controller;
    public SpatialVolumeStream Stream { get; }
    public RenderOriginController Origin { get; }
    public PhysicalPlayerView Player => _controller.GetPhysicalPlayerView();

    public PhysicalWorldBinding(GameSessionController controller)
    {
        _controller = controller ?? throw new ArgumentNullException(nameof(controller));
        var spatial = controller.Spatial ?? throw new InvalidOperationException("Session has no universal spatial grid.");
        Stream = new SpatialVolumeStream(spatial, controller.Session.GetDigState);
        try
        {
            controller.EnablePhysicalMovement(Stream.Queries);
            Origin = new RenderOriginController(Player.Position, spatial.SegmentSizeTiles);
            Refresh();
        }
        catch
        {
            Stream.Dispose();
            throw;
        }
    }

    /// <summary>Call after advancing Core, before updating renderer transforms.</summary>
    public void Refresh()
    {
        var position = Player.Position;
        Origin.Update(position);
        Stream.Update(position);
    }

    public void Dispose() => Stream.Dispose();
}
