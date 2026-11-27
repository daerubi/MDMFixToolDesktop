using System;
using System.Runtime.InteropServices;
using System.Text;

namespace MDMFixToolClone
{
    /// <summary>
    /// P/Invoke wrapper untuk Win32 API yang digunakan oleh MDMFixTool asli:
    /// SetupAPI (enumerasi perangkat), AdvAPI32 (registry), Ole32 (GUID),
    /// Kernel32 (versi OS), User32 (GUI), Shell32 (dialog), WinHTTP (jaringan).
    /// </summary>
    public static class NativeMethods
    {
        // === Kernel32 ===
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern uint GetVersion();

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool GetVersionExW(ref OSVERSIONINFOEXW lpVersionInformation);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        public struct OSVERSIONINFOEXW
        {
            public int dwOSVersionInfoSize;
            public uint dwMajorVersion;
            public uint dwMinorVersion;
            public uint dwBuildNumber;
            public uint dwPlatformId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)]
            public string szCSDVersion;
            public ushort wServicePackMajor;
            public ushort wServicePackMinor;
            public ushort wSuiteMask;
            public byte wProductType;
            public byte wReserved;
        }

        // === SetupAPI ===
        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern IntPtr SetupDiGetClassDevsW(
            ref Guid classGuid,
            [MarshalAs(UnmanagedType.LPWStr)] string? enumerator,
            IntPtr hwndParent,
            uint flags);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiEnumDeviceInfo(
            IntPtr deviceInfoSet,
            uint memberIndex,
            ref SP_DEVINFO_DATA deviceInfoData);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceInstanceIdW(
            IntPtr deviceInfoSet,
            ref SP_DEVINFO_DATA deviceInfoData,
            StringBuilder instanceId,
            int instanceIdSize,
            out int requiredSize);

        [DllImport("setupapi.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetupDiGetDeviceRegistryPropertyW(
            IntPtr deviceInfoSet,
            ref SP_DEVINFO_DATA deviceInfoData,
            uint property,
            out uint propertyRegDataType,
            byte[] propertyBuffer,
            int propertyBufferSize,
            out int requiredSize);

        [DllImport("setupapi.dll", SetLastError = true)]
        public static extern bool SetupDiDestroyDeviceInfoList(IntPtr deviceInfoSet);

        [StructLayout(LayoutKind.Sequential)]
        public struct SP_DEVINFO_DATA
        {
            public int cbSize;
            public Guid classGuid;
            public uint devInst;
            public IntPtr reserved;
        }

        // === AdvAPI32 (Registry) ===
        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegOpenKeyExW(
            IntPtr hKey,
            string lpSubKey,
            uint ulOptions,
            uint samDesired,
            out IntPtr phkResult);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegDeleteTreeW(IntPtr hKey, [MarshalAs(UnmanagedType.LPWStr)] string lpSubKey);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegDeleteKeyExW(
            IntPtr hKey,
            string lpSubKey,
            uint samDesired,
            uint reserved);

        [DllImport("advapi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int RegSetValueExW(
            IntPtr hKey,
            string lpValueName,
            uint reserved,
            uint dwType,
            byte[] lpData,
            uint cbData);

        [DllImport("advapi32.dll", SetLastError = true)]
        public static extern int RegCloseKey(IntPtr hKey);

        // === Ole32 (GUID) ===
        [DllImport("ole32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int IsEqualGUID(ref Guid rguid1, ref Guid rguid2);

        // === User32 ===
        [DllImport("user32.dll", SetLastError = true)]
        public static extern bool MoveWindow(IntPtr hWnd, int X, int Y, int nWidth, int nHeight, bool bRepaint);

        // === Crypt32 (sertifikat) ===
        [DllImport("crypt32.dll", SetLastError = true)]
        public static extern IntPtr CertOpenStore(
            int storeProvider,
            uint encodingType,
            IntPtr cryptProv,
            uint flags,
            [MarshalAs(UnmanagedType.LPWStr)] string para);

        [DllImport("crypt32.dll", SetLastError = true)]
        public static extern IntPtr CertEnumCertificatesInStore(IntPtr certStore, IntPtr prevCertContext);

        [DllImport("crypt32.dll", SetLastError = true)]
        public static extern bool CertCloseStore(IntPtr certStore, uint flags);

        [DllImport("crypt32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int CertGetNameStringW(
            IntPtr certContext,
            uint nameType,
            uint flags,
            IntPtr typePara,
            StringBuilder name,
            int nameSize);

        // === Shell32 ===
        [DllImport("shell32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern int SHGetKnownFolderPath(
            [MarshalAs(UnmanagedType.LPStruct)] Guid rfid,
            uint dwFlags,
            IntPtr hToken,
            out IntPtr ppszPath);

        // Constants
        public const uint DIGCF_PRESENT = 0x00000002;
        public const uint DIGCF_ALLCLASSES = 0x00000004;
        public const uint KEY_ALL_ACCESS = 0xF003F;
        public const uint KEY_READ = 0x20019;
        public const uint KEY_WRITE = 0x20006;
        public const uint REG_SZ = 1;
        public const uint REG_DWORD = 4;
        public static readonly IntPtr HKEY_LOCAL_MACHINE = new IntPtr(unchecked((int)0x80000002));
        public static readonly IntPtr HKEY_CURRENT_USER = new IntPtr(unchecked((int)0x80000001));
        public const int ERROR_SUCCESS = 0;
        public const int ERROR_FILE_NOT_FOUND = 2;
        public const int ERROR_NO_MORE_ITEMS = 259;
        public const int CERT_STORE_PROV_SYSTEM = 10;
        public const uint CERT_SYSTEM_STORE_CURRENT_USER = 0x00010000;
        public const uint CERT_SYSTEM_STORE_LOCAL_MACHINE = 0x00020000;
        public const uint CERT_STORE_READONLY_FLAG = 0x00008000;
        public const uint CERT_NAME_SIMPLE_DISPLAY_TYPE = 4;
        public const uint SPDRP_DEVICEDESC = 0x00000000;
        public const uint SPDRP_CLASS = 0x00000007;
        public const uint SPDRP_FRIENDLYNAME = 0x0000000C;

        // FOLDERID_ProgramData untuk penyimpanan konfigurasi
        public static readonly Guid FOLDERID_ProgramData = new Guid("62AB5D82-FDC1-483A-8587-4358E23F9C8A");
    }

    /// <summary>
    /// Informasi versi Windows yang terdeteksi.
    /// </summary>
    public class OsVersionInfo
    {
        public uint Major { get; set; }
        public uint Minor { get; set; }
        public uint Build { get; set; }
        public string ServicePack { get; set; } = string.Empty;
        public string FullString => $"{Major}.{Minor}.{Build} {ServicePack}".Trim();
    }
}
