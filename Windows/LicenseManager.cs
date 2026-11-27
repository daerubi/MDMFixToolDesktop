using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.Win32;

namespace MDMFixToolClone
{
    /// <summary>
    /// Manajer lisensi berbasis MachineGuid + file lisensi JSON di ProgramData.
    /// Mendukung lisensi terikat GUID mesin dan daftar GUID yang diizinkan.
    /// </summary>
    public class LicenseManager
    {
        private class LicenseFile
        {
            public List<string> AllowedMachineGuids { get; set; } = new();
            public string? Owner { get; set; }
            public string? IssuedAt { get; set; }
        }

        private static readonly string LicenseDir =
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
                         "MDMFixToolClone");
        private static readonly string LicensePath = Path.Combine(LicenseDir, "license.json");

        /// <summary>MachineGuid asli dari registry Windows.</summary>
        public string MachineGuid { get; } = ReadMachineGuid();

        public string Status { get; private set; } = "Tidak diperiksa";

        private static string ReadMachineGuid()
        {
            try
            {
                using var key = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Cryptography");
                var value = key?.GetValue("MachineGuid") as string;
                if (!string.IsNullOrWhiteSpace(value))
                    return value;
            }
            catch (Exception ex)
            {
                Logger.Log($"[LicenseManager] Gagal membaca MachineGuid: {ex.Message}");
            }
            return Guid.NewGuid().ToString(); // fallback untuk mesin non-Windows / terproteksi
        }

        /// <summary>
        /// Periksa lisensi. Mengembalikan true jika MachineGuid terdaftar.
        /// Jika file lisensi belum ada, dibuat template kosong dan mode uji coba aktif.
        /// </summary>
        public bool IsLicensed()
        {
            try
            {
                if (!File.Exists(LicensePath))
                {
                    Directory.CreateDirectory(LicenseDir);
                    var template = new LicenseFile { Owner = "", IssuedAt = DateTime.UtcNow.ToString("O") };
                    File.WriteAllText(LicensePath,
                        JsonSerializer.Serialize(template, new JsonSerializerOptions { WriteIndented = true }));
                    Status = "Mode uji coba - file lisensi template dibuat";
                    Logger.Log($"[LicenseManager] {Status}: {LicensePath}");
                    return true;
                }

                var json = File.ReadAllText(LicensePath);
                var license = JsonSerializer.Deserialize<LicenseFile>(json);
                if (license == null)
                {
                    Status = "File lisensi rusak";
                    return false;
                }

                foreach (var allowed in license.AllowedMachineGuids)
                {
                    if (string.Equals(allowed, MachineGuid, StringComparison.OrdinalIgnoreCase))
                    {
                        Status = $"Terlisensi (pemilik: {license.Owner ?? "-"})";
                        Logger.Log($"[LicenseManager] {Status}");
                        return true;
                    }
                }

                Status = "MachineGuid tidak terdaftar dalam lisensi";
                Logger.Log($"[LicenseManager] {Status} | MachineGuid={MachineGuid}");
                return false;
            }
            catch (Exception ex)
            {
                Status = $"Error lisensi: {ex.Message}";
                Logger.Log($"[LicenseManager] {Status}");
                return false;
            }
        }

        /// <summary>Daftarkan MachineGuid mesin ini ke file lisensi.</summary>
        public bool ActivateThisMachine(string owner)
        {
            try
            {
                Directory.CreateDirectory(LicenseDir);
                LicenseFile license;
                if (File.Exists(LicensePath))
                {
                    var json = File.ReadAllText(LicensePath);
                    license = JsonSerializer.Deserialize<LicenseFile>(json) ?? new LicenseFile();
                }
                else
                {
                    license = new LicenseFile();
                }

                if (!license.AllowedMachineGuids.Contains(MachineGuid, StringComparer.OrdinalIgnoreCase))
                    license.AllowedMachineGuids.Add(MachineGuid);
                license.Owner = owner;
                license.IssuedAt = DateTime.UtcNow.ToString("O");

                File.WriteAllText(LicensePath,
                    JsonSerializer.Serialize(license, new JsonSerializerOptions { WriteIndented = true }));
                Status = $"Mesin terdaftar (pemilik: {owner})";
                Logger.Log($"[LicenseManager] {Status}");
                return true;
            }
            catch (Exception ex)
            {
                Status = $"Gagal aktivasi: {ex.Message}";
                Logger.Log($"[LicenseManager] {Status}");
                return false;
            }
        }
    }
}
