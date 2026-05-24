using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using RandomDungeonFighter.CoreGameEngine.Physical.Components;
using RandomDungeonFighter.GraphicsEngine.Services.Rendering;

namespace RandomDungeonFighter.GraphicsEngine.Tests.Services.Rendering;

[TestFixture]
public sealed class LimbTextureCacheTest
{
    private GraphicsDevice? _device;

    [OneTimeSetUp]
    public void FixtureSetUp()
    {
        var pp = new PresentationParameters
        {
            BackBufferWidth = 32,
            BackBufferHeight = 32,
            BackBufferFormat = SurfaceFormat.Color,
            DepthStencilFormat = DepthFormat.None,
            IsFullScreen = false,
        };
        _device = new GraphicsDevice(GraphicsAdapter.DefaultAdapter, GraphicsProfile.HiDef, pp);
    }

    [OneTimeTearDown]
    public void FixtureTearDown() => _device?.Dispose();

    [Test]
    public void EnsureSpeciesLoaded_EmptySpeciesId_DoesNotInvokeLoader()
    {
        var paths = new List<string>();
        var cache = new LimbTextureCache();
        cache.EnsureSpeciesLoaded("", path =>
        {
            paths.Add(path);
            return null;
        });
        cache.EnsureSpeciesLoaded("   ", path =>
        {
            paths.Add(path);
            return null;
        });

        Assert.That(paths, Is.Empty);
    }

    [Test]
    public void EnsureSpeciesLoaded_FirstCall_RequestsAllLimbPaths()
    {
        var paths = new List<string>();
        var cache = new LimbTextureCache();
        cache.EnsureSpeciesLoaded("Orc", path =>
        {
            paths.Add(path);
            return null;
        });

        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Head"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Torso"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/UpperArm"));
        Assert.That(paths, Does.Contain("Images/Creatures/Orc/Limbs/Mandible"));
        Assert.That(paths.Count, Is.EqualTo(18));
    }

    [Test]
    public void EnsureSpeciesLoaded_SecondCallSameSpecies_DoesNotReload()
    {
        var paths = new List<string>();
        var cache = new LimbTextureCache();
        cache.EnsureSpeciesLoaded("Goblin", path =>
        {
            paths.Add(path);
            return null;
        });
        var afterFirst = paths.Count;
        cache.EnsureSpeciesLoaded("Goblin", path =>
        {
            paths.Add(path);
            return null;
        });

        Assert.That(afterFirst, Is.GreaterThan(0));
        Assert.That(paths.Count, Is.EqualTo(afterFirst));
    }

    [Test]
    public void TryGet_EmptySpeciesId_ReturnsNull()
    {
        var cache = new LimbTextureCache();
        cache.EnsureSpeciesLoaded("Orc", _ => null);

        Assert.That(cache.TryGet("", BodyPartType.Head), Is.Null);
        Assert.That(cache.TryGet("Orc", BodyPartType.Head), Is.Null);
    }

    [Test]
    public void TryGet_ReturnsLoadedTexture()
    {
        Texture2D? headTex = null;
        var cache = new LimbTextureCache();
        cache.EnsureSpeciesLoaded("Elf", path =>
        {
            if (path.EndsWith("/Head", StringComparison.Ordinal))
            {
                headTex = new Texture2D(_device!, 1, 1);
                headTex.SetData([Color.White]);
                return headTex;
            }

            return null;
        });

        Assert.That(cache.TryGet("Elf", BodyPartType.Head), Is.SameAs(headTex));
        Assert.That(cache.TryGet("Elf", BodyPartType.Foot), Is.Null);
    }
}
