using System;
using System.IO;

namespace MDMFixToolClone
{
    /// <summary>
    /// Logger sederhana: mencetak ke konsol dan file log di ProgramData,
    /// dengan event untuk UI.
    /// </summary>
    public static class Logger
    {
        private static readonly string LogPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                         "MDMFixToolClone", "mdmfixtool.log");

        public static event Action<string>? LogAdded;

        public static void Log(string message)
        {
            var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
            Console.WriteLine(line);
            LogAdded?.Invoke(line);

            try
            {
                var dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);
                File.AppendAllText(LogPath, line + Environment.NewLine);
            }
            catch
            {
                // Jika gagal menulis file, abaikan agar tidak mengganggu UI
            }
        }
    }
}
