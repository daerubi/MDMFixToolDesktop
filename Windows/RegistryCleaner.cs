using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace MDMFixToolClone
{
    /// <summary>
    /// Membersihkan kunci registry terkait MDM / KG / IT Admin,
    /// menggunakan RegOpenKeyExW, RegDeleteKeyExW, RegSetValueExW (mirip MDMFixTool asli).
    /// </summary>
    public class RegistryCleaner
    {
        /// <summary>
        /// Daftar jalur registry yang umum digunakan oleh MDM/KG (contoh awal).
        /// Pengguna dapat menambahkan sendiri melalui UI.
        /// </summary>
        public static readonly List<string> DefaultMdmRegistryPaths = new()
        {
            @"SOFTWARE\Microsoft\MDM",
            @"SOFTWARE\WOW6432Node\Microsoft\MDM",
            @"SOFTWARE\Microsoft\Enrollments",
            @"SOFTWARE\WOW6432Node\Microsoft\Enrollments",
        };

        /// <summary>
        /// Hapus satu kunci registry (dan nilai di dalamnya) dari HKLM atau HKCU.
        /// </summary>
        /// <param name="hive">NativeMethods.HKEY_LOCAL_MACHINE atau HKEY_CURRENT_USER</param>
        /// <param name="subKey">Jalur kunci, contoh: SOFTWARE\Microsoft\MDM</param>
        /// <returns>true jika berhasil atau kunci tidak ditemukan</returns>
        public enum DeleteOutcome { Deleted, NotFound, Failed }

        public DeleteOutcome DeleteKeyOutcome(IntPtr hive, string subKey)
        {
            // Cek keberadaan kunci. RegDeleteTreeW akan menghapus kunci beserta
            // seluruh nilai dan subkunci di bawahnya (benar untuk kunci non-kosong).
            int ret = NativeMethods.RegOpenKeyExW(hive, subKey, 0, NativeMethods.KEY_READ, out IntPtr hKey);
            if (ret != NativeMethods.ERROR_SUCCESS)
            {
                if (ret == NativeMethods.ERROR_FILE_NOT_FOUND)
                {
                    Logger.Log($"[RegistryCleaner] Kunci tidak ditemukan: {subKey}");
                    return DeleteOutcome.NotFound;
                }
                Logger.Log($"[RegistryCleaner] RegOpenKeyExW gagal ({subKey}): error={ret}");
                return DeleteOutcome.Failed;
            }
            NativeMethods.RegCloseKey(hKey);

            try
            {
                int delRet = NativeMethods.RegDeleteTreeW(hive, subKey);
                if (delRet != NativeMethods.ERROR_SUCCESS)
                {
                    if (delRet == NativeMethods.ERROR_FILE_NOT_FOUND)
                        return DeleteOutcome.NotFound;
                    Logger.Log($"[RegistryCleaner] RegDeleteTreeW gagal ({subKey}): error={delRet}");
                    return DeleteOutcome.Failed;
                }

                Logger.Log($"[RegistryCleaner] Berhasil membersihkan: {subKey}");
                return DeleteOutcome.Deleted;
            }
            catch (Exception ex)
            {
                Logger.Log($"[RegistryCleaner] Exception saat menghapus {subKey}: {ex.Message}");
                return DeleteOutcome.Failed;
            }
        }

        /// <summary>Kompatibilitas: versi boolean dari DeleteKeyOutcome.</summary>
        public bool DeleteKey(IntPtr hive, string subKey) =>
            DeleteKeyOutcome(hive, subKey) != DeleteOutcome.Failed;

        /// <summary>
        /// Hapus daftar kunci registry dari HKLM dan HKCU.
        /// </summary>
        public CleanResult CleanMultiple(List<string> paths)
        {
            var result = new CleanResult { Total = paths.Count };
            IntPtr[] hives = { NativeMethods.HKEY_LOCAL_MACHINE, NativeMethods.HKEY_CURRENT_USER };

            foreach (var path in paths)
            {
                bool anyDeleted = false;
                bool anyFailed = false;
                foreach (var hive in hives)
                {
                    // Coba semua hive: kunci bisa ada di HKLM, HKCU, atau keduanya.
                    var outcome = DeleteKeyOutcome(hive, path);
                    if (outcome == DeleteOutcome.Deleted) anyDeleted = true;
                    if (outcome == DeleteOutcome.Failed) anyFailed = true;
                }

                string status = anyDeleted ? "DIHAPUS" : anyFailed ? "GAGAL" : "TIDAK ADA";
                if (anyDeleted) result.Successed++;
                else if (anyFailed) result.Failed++;
                else result.NotFound++;
                result.Details.Add($"{status} | {path}");
            }

            return result;
        }
    }

    public class CleanResult
    {
        public int Total { get; set; }
        public int Successed { get; set; }
        public int Failed { get; set; }
        public int NotFound { get; set; }
        public List<string> Details { get; set; } = new();
    }
}
