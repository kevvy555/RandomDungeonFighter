using System;
using System.IO;
using System.Text;

namespace RandomDungeonFighter.CoreGameEngine.Items.Utilities
{
    public static class AtomicFileWriter
    {
        public static void WriteAllTextAtomic(string path, string contents, Encoding? encoding = null)
        {
            encoding ??= new UTF8Encoding(encoderShouldEmitUTF8Identifier: false);
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrWhiteSpace(dir))
                Directory.CreateDirectory(dir);

            var tmp = path + ".tmp";
            File.WriteAllText(tmp, contents, encoding);

            // Replace atomically where possible
            if (File.Exists(path))
            {
                var bak = path + ".bak";
                try
                {
                    File.Replace(tmp, path, bak, ignoreMetadataErrors: true);
                }
                catch
                {
                    // Fallback
                    File.Copy(tmp, path, overwrite: true);
                    File.Delete(tmp);
                }
            }
            else
            {
                File.Move(tmp, path);
            }
        }
    }
}
