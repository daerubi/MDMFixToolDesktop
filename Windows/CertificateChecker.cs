using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MDMFixToolClone
{
    /// <summary>
    /// Memeriksa sertifikat MDM di certificate store Windows via crypt32.dll.
    /// Mencari subject/issuer yang mengandung penanda MDM, Intune, Knox, Company Portal, dll.
    /// </summary>
    public class CertificateChecker
    {
        private static readonly string[] MdmMarkers =
        {
            "MDM", "Mobile Device Management", "Intune", "Company Portal",
            "Microsoft Endpoint Manager", "Knox", "Samsung Knox", "MobileIron",
            "AirWatch", "Workspace ONE", "Jamf", "IT Admin", "Enrollment"
        };

        public class CertificateHit
        {
            public string Store { get; set; } = string.Empty;
            public string Subject { get; set; } = string.Empty;
            public string MatchedMarker { get; set; } = string.Empty;
        }

        /// <summary>
        /// Pindai store MY dan ROOT pada HKCU serta HKLM.
        /// </summary>
        public List<CertificateHit> FindMdmCertificates()
        {
            var hits = new List<CertificateHit>();

            (string name, uint flags)[] stores =
            {
                ("MY",   NativeMethods.CERT_SYSTEM_STORE_CURRENT_USER),
                ("ROOT", NativeMethods.CERT_SYSTEM_STORE_CURRENT_USER),
                ("MY",   NativeMethods.CERT_SYSTEM_STORE_LOCAL_MACHINE),
                ("ROOT", NativeMethods.CERT_SYSTEM_STORE_LOCAL_MACHINE),
            };

            foreach (var (storeName, storeFlag) in stores)
            {
                IntPtr store = NativeMethods.CertOpenStore(
                    NativeMethods.CERT_STORE_PROV_SYSTEM,
                    0,
                    IntPtr.Zero,
                    storeFlag | NativeMethods.CERT_STORE_READONLY_FLAG,
                    storeName);

                if (store == IntPtr.Zero)
                {
                    Logger.Log($"[CertificateChecker] Gagal membuka store {storeName} flag={storeFlag:X}, error={Marshal.GetLastWin32Error()}");
                    continue;
                }

                try
                {
                    IntPtr ctx = IntPtr.Zero;
                    while (true)
                    {
                        ctx = NativeMethods.CertEnumCertificatesInStore(store, ctx);
                        if (ctx == IntPtr.Zero)
                            break;

                        try
                        {
                            string subject = GetName(ctx);
                            string? marker = FindMarker(subject);
                            if (marker != null)
                            {
                                hits.Add(new CertificateHit
                                {
                                    Store = $"{(storeFlag == NativeMethods.CERT_SYSTEM_STORE_CURRENT_USER ? "HKCU" : "HKLM")}\\{storeName}",
                                    Subject = subject,
                                    MatchedMarker = marker
                                });
                                Logger.Log($"[CertificateChecker] MDM cert terdeteksi: {subject} ({marker})");
                            }
                        }
                        finally
                        {
                            // CertEnumCertificatesInStore akan membebaskan konteks sebelumnya
                            // pada iterasi berikutnya atau saat loop selesai.
                        }
                    }
                }
                finally
                {
                    NativeMethods.CertCloseStore(store, 0);
                }
            }

            return hits;
        }

        public bool HasMdmCertificate()
        {
            var hits = FindMdmCertificates();
            Logger.Log($"[CertificateChecker] Total sertifikat MDM terdeteksi: {hits.Count}");
            return hits.Count > 0;
        }

        private static string GetName(IntPtr certContext)
        {
            var sb = new StringBuilder(512);
            int len = NativeMethods.CertGetNameStringW(
                certContext,
                NativeMethods.CERT_NAME_SIMPLE_DISPLAY_TYPE,
                0,
                IntPtr.Zero,
                sb,
                sb.Capacity);
            return len > 1 ? sb.ToString() : string.Empty;
        }

        private static string? FindMarker(string subject)
        {
            if (string.IsNullOrWhiteSpace(subject)) return null;
            foreach (var marker in MdmMarkers)
                if (subject.IndexOf(marker, StringComparison.OrdinalIgnoreCase) >= 0)
                    return marker;
            return null;
        }
    }
}
