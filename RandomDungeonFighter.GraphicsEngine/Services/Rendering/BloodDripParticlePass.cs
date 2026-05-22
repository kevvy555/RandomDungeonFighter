using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Nez;
using Nez.Particles;

namespace RandomDungeonFighter.GraphicsEngine.Rendering;

/// <summary>
/// Renders blood drip emitters in the dungeon sprite batch (world-anchored screen positions).
/// </summary>
internal static class BloodDripParticlePass
{
    public static void Render(IEnumerable<ParticleEmitter> emitters, Batcher batcher, Camera camera)
    {
        var matrix = (Matrix)camera.TransformMatrix;
        var currentMaterial = Material.DefaultMaterial;
        var batchBegun = false;

        foreach (var emitter in emitters)
        {
            if (!emitter.Enabled)
                continue;

            var nextMaterial = emitter.Material ?? Material.DefaultMaterial;
            if (!batchBegun)
            {
                batcher.End();
                batcher.Begin(nextMaterial, matrix);
                if (nextMaterial.Effect != null)
                    nextMaterial.OnPreRender(camera);
                currentMaterial = nextMaterial;
                batchBegun = true;
            }
            else if (nextMaterial != currentMaterial)
            {
                currentMaterial = nextMaterial;
                if (currentMaterial.Effect != null)
                    currentMaterial.OnPreRender(camera);
                batcher.End();
                batcher.Begin(currentMaterial, matrix);
            }

            emitter.Render(batcher, camera);
        }

        if (batchBegun)
            batcher.End();
    }
}
