
namespace MineIT.WorldGeneration.Terrain.Sampling;

public interface IPlanetSurfaceSampler
{
    SurfaceSample Sample(SurfaceSampleRequest request);

    void SampleGrid(
        SurfaceGridSampleRequest request,
        SurfaceSample[] output,
        SurfaceGridSampleOptions options = default)
    {
        var expectedLength = checked(request.Width * request.Height);
        if (output.Length != expectedLength)
            throw new ArgumentException($"Output array length {output.Length} does not match grid size {expectedLength}.", nameof(output));

        var index = 0;
        for (var z = 0; z < request.Height; z++)
        {
            for (var x = 0; x < request.Width; x++)
            {
                options.CancellationToken.ThrowIfCancellationRequested();
                var u = request.OriginU + (x * request.StepU);
                var v = request.OriginV + (z * request.StepV);
                var address = new CubeSphereSurfaceAddress(request.FaceId, u, v, 0d);
                output[index++] = Sample(new SurfaceSampleRequest(
                    request.PlanetId,
                    address,
                    request.IncludeSlope,
                    request.IncludeInlandHydrology));
            }
        }
    }
}
