using System;
using System.IO;
using System.Linq;

#if NET
#nullable disable
#endif

namespace SRMultiplayer
{
    internal static class PlayerSaveFile
    {
        internal static bool IsWorldFileName(string name)
        {
            return !string.IsNullOrWhiteSpace(name) && name != "." && name != ".." &&
                name.IndexOfAny(Path.GetInvalidFileNameChars()) < 0 &&
                name.IndexOf('/') < 0 && name.IndexOf('\\') < 0 && name.IndexOf(':') < 0;
        }

        // Only a missing pair means a new player. Never treat a broken save as empty.
        internal static byte[] Read(string path, Action<byte[]> validate, out bool recovered)
        {
            recovered = false;
            try
            {
                var bytes = File.ReadAllBytes(path);
                validate(bytes);
                return bytes;
            }
            catch (Exception e) when (e is FileNotFoundException || e is DirectoryNotFoundException ||
                                      e is InvalidDataException)
            {
                if (!File.Exists(path + ".bak"))
                {
                    if (e is InvalidDataException) throw;
                    return null;
                }
                var bytes = File.ReadAllBytes(path + ".bak");
                validate(bytes);
                recovered = true;
                return bytes;
            }
        }

        internal static void Write(string path, Action<Stream> serialize, Action<byte[]> validate = null)
        {
            var folder = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(folder))
                throw new ArgumentException("Player save path must include a directory.", nameof(path));

            byte[] expected;
            using (var buffer = new MemoryStream())
            {
                serialize(buffer);
                expected = buffer.ToArray();
            }
            if (expected.Length == 0) throw new InvalidDataException("Empty player save.");
            validate?.Invoke(expected);

            Directory.CreateDirectory(folder);
            var backup = path + ".bak";
            if (File.Exists(path))
            {
                var previous = File.ReadAllBytes(path);
                if (previous.SequenceEqual(expected)) return;
                try { validate?.Invoke(previous); }
                catch (InvalidDataException)
                {
                    // Preserve the last valid backup when replacing a damaged main file.
                    backup = path + ".damaged-" + Guid.NewGuid().ToString("N");
                }
            }

            var temporary = Path.Combine(folder, ".srmp-" + Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    stream.Write(expected, 0, expected.Length);
                    stream.Flush(flushToDisk: true);
                }
                Verify(temporary, expected);
                if (File.Exists(path))
                    File.Replace(temporary, path, backup);
                else
                    File.Move(temporary, path);
                Verify(path, expected);
            }
            finally
            {
                File.Delete(temporary);
            }
        }

        private static void Verify(string path, byte[] expected)
        {
            if (!File.ReadAllBytes(path).SequenceEqual(expected))
                throw new IOException("Player save verification failed: " + Path.GetFileName(path));
        }
    }
}
