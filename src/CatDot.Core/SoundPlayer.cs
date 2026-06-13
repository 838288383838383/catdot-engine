using System;
using System.IO;
using System.Reflection;

namespace CatDot.Core
{
    public static class CatSoundPlayer
    {
        public static void PlayMeow()
        {
            PlayEmbeddedSound("CatDot.Core.Sounds.meow.mp3");
        }

        public static void PlayExplosion()
        {
            PlayEmbeddedSound("CatDot.Core.Sounds.explosion.mp3");
        }

        public static void PlaySound(string resourceName)
        {
            PlayEmbeddedSound(resourceName);
        }

        private static void PlayEmbeddedSound(string resourceName)
        {
            try
            {
                var assembly = Assembly.GetExecutingAssembly();
                using (var stream = assembly.GetManifestResourceStream(resourceName))
                {
                    if (stream == null)
                    {
                        var path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Sounds", Path.GetFileName(resourceName));
                        if (File.Exists(path))
                        {
                            PlayFile(path);
                        }
                        return;
                    }

                    var tempPath = Path.Combine(Path.GetTempPath(), "catdot_sound.mp3");
                    using (var fileStream = File.Create(tempPath))
                    {
                        stream.CopyTo(fileStream);
                    }
                    PlayFile(tempPath);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Failed to play sound: {ex.Message}");
            }
        }

        private static void PlayFile(string path)
        {
            try
            {
                var process = new System.Diagnostics.Process();
                process.StartInfo.FileName = "cmd.exe";
                process.StartInfo.Arguments = $"/c start /min \"\" \"{path}\"";
                process.StartInfo.UseShellExecute = false;
                process.StartInfo.CreateNoWindow = true;
                process.Start();
            }
            catch { }
        }
    }
}
