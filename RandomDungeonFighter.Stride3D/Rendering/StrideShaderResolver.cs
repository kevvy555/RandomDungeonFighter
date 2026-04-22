using Stride.Core.IO;
using Stride.Engine;
using Stride.Engine.Design;
using Stride.Rendering;
using Stride.Shaders.Compiler;

namespace RandomDungeonFighter.Stride3D.Rendering;

/// <summary>
/// Configures the Stride <see cref="EffectSystem"/> to locate shader source files
/// (.sdsl / .sdfx) that were copied from NuGet cache into the output's shaders/ folder
/// by the MSBuild CopyStrideShaders target.  Without this, the runtime shader compiler
/// cannot find the built-in Stride shaders (code-only project, no Game Studio).
/// </summary>
public static class StrideShaderResolver
{
    /// <summary>
    /// Replaces the <see cref="EffectSystem.Compiler"/> with one backed by a file
    /// provider that reads shader sources from <c>AppContext.BaseDirectory</c>.
    /// Call this after <see cref="Stride.Games.GameBase.Initialize"/>.
    /// </summary>
    public static void Configure(Game game)
    {
        var effectSystem = game.Services.GetService<EffectSystem>();
        if (effectSystem is null)
            return;

        var provider = new ShaderFileProvider(AppContext.BaseDirectory);

        // The EffectCompilerCache requires a DatabaseFileProvider for bytecode
        // caching.  Pass the one Stride already created in PrepareContext() so
        // the cache wrapper doesn't throw.
        var database = game.Content.FileProvider;

        effectSystem.Compiler = EffectCompilerFactory.CreateEffectCompiler(
            provider,
            effectSystem,
            effectCompilationMode: EffectCompilationMode.Local,
            database: database);
    }

    /// <summary>
    /// A minimal <see cref="VirtualFileProviderBase"/> that maps virtual shader
    /// URLs (e.g. <c>"shaders/MaterialSurfaceStreaming.sdsl"</c>) to physical files
    /// under a root directory.
    /// </summary>
    private sealed class ShaderFileProvider : VirtualFileProviderBase
    {
        private readonly string _baseDir;

        public ShaderFileProvider(string baseDir)
            : base(null)
        {
            _baseDir = baseDir;
        }

        public override Stream OpenStream(
            string url,
            VirtualFileMode mode,
            VirtualFileAccess access,
            VirtualFileShare share = VirtualFileShare.Read,
            StreamFlags streamFlags = StreamFlags.None)
        {
            var path = ResolvePath(url);

            return mode switch
            {
                VirtualFileMode.Open =>
                    new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read),

                VirtualFileMode.Create or VirtualFileMode.CreateNew =>
                    CreateWriteStream(path),

                VirtualFileMode.OpenOrCreate =>
                    File.Exists(path)
                        ? new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.Read)
                        : CreateWriteStream(path),

                _ => throw new NotSupportedException($"VirtualFileMode '{mode}' is not supported.")
            };
        }

        public override bool FileExists(string url)
        {
            return File.Exists(ResolvePath(url));
        }

        public override string[] ListFiles(
            string url,
            string searchPattern,
            VirtualSearchOption searchOption)
        {
            var dir = ResolvePath(url);
            if (!Directory.Exists(dir))
                return [];

            var option = searchOption == VirtualSearchOption.AllDirectories
                ? SearchOption.AllDirectories
                : SearchOption.TopDirectoryOnly;

            return Directory.GetFiles(dir, searchPattern, option)
                .Select(f => f[(dir.Length + 1)..].Replace(Path.DirectorySeparatorChar, '/'))
                .ToArray();
        }

        private string ResolvePath(string url)
        {
            // Normalise forward slashes to OS path separator.
            return Path.Combine(_baseDir, url.Replace('/', Path.DirectorySeparatorChar));
        }

        private static FileStream CreateWriteStream(string path)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            return new FileStream(path, FileMode.Create, FileAccess.ReadWrite);
        }
    }
}
