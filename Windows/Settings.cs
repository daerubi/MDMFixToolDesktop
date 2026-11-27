using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;

namespace MDMFixToolClone
{
    /// <summary>
    /// Konfigurasi aplikasi disimpan di file JSON di folder ProgramData.
    /// </summary>
    public class AppSettings
    {
        public List<string> CustomRegistryPaths { get; set; } = new();
        public string? ServerUrl { get; set; }
        public bool AutoScanOnStart { get; set; }
        public bool ShowTrayIcon { get; set; } = true;
        public string Language { get; set; } = "id-ID";

        private static readonly string ConfigPath =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                         "MDMFixToolClone", "settings.json");

        public static AppSettings Load()
        {
            try
            {
                if (File.Exists(ConfigPath))
                {
                    var json = File.ReadAllText(ConfigPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch (Exception ex)
            {
                Logger.Log($"[Settings] Gagal membaca konfigurasi: {ex.Message}");
            }
            return new AppSettings();
        }

        public void Save()
        {
            try
            {
                var dir = Path.GetDirectoryName(ConfigPath);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
                    Directory.CreateDirectory(dir);

                var json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(ConfigPath, json);
            }
            catch (Exception ex)
            {
                Logger.Log($"[Settings] Gagal menyimpan konfigurasi: {ex.Message}");
            }
        }
    }
}
