using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;

namespace MDMFixToolClone
{
    /// <summary>
    /// Pindai perangkat MDM / KG / IT Admin yang terhubung via SetupAPI,
    /// sama seperti MDMFixTool asli yang memakai SetupDiGetClassDevsW.
    /// </summary>
    public class DeviceScanner
    {
        public class DeviceInfo
        {
            public string? InstanceId { get; set; }
            public string? Description { get; set; }
            public string? ClassGuid { get; set; }
            public string? ClassName { get; set; }
            public uint DevInst { get; set; }
            public bool IsPresent { get; set; }
        }

        /// <summary>
        /// Enumerasi semua device class yang ada di sistem.
        /// </summary>
        public List<DeviceInfo> ScanAllClasses()
        {
            var devices = new List<DeviceInfo>();
            var allClasses = Guid.Empty;

            IntPtr hDevInfo = NativeMethods.SetupDiGetClassDevsW(
                ref allClasses,
                null,
                IntPtr.Zero,
                NativeMethods.DIGCF_PRESENT | NativeMethods.DIGCF_ALLCLASSES);

            if (hDevInfo == IntPtr.Zero || hDevInfo.ToInt64() == -1)
            {
                int err = Marshal.GetLastWin32Error();
                Logger.Log($"[DeviceScanner] SetupDiGetClassDevsW gagal, error={err}");
                return devices;
            }

            try
            {
                uint index = 0;
                var data = new NativeMethods.SP_DEVINFO_DATA
                {
                    cbSize = Marshal.SizeOf<NativeMethods.SP_DEVINFO_DATA>()
                };

                while (NativeMethods.SetupDiEnumDeviceInfo(hDevInfo, index, ref data))
                {
                    devices.Add(new DeviceInfo
                    {
                        InstanceId = ReadInstanceId(hDevInfo, ref data),
                        Description = ReadRegistryString(hDevInfo, ref data,
                                         NativeMethods.SPDRP_FRIENDLYNAME)
                                      ?? ReadRegistryString(hDevInfo, ref data,
                                         NativeMethods.SPDRP_DEVICEDESC)
                                      ?? "Tanpa deskripsi",
                        ClassName = ReadRegistryString(hDevInfo, ref data, NativeMethods.SPDRP_CLASS),
                        ClassGuid = data.classGuid.ToString(),
                        DevInst = data.devInst,
                        IsPresent = true
                    });
                    index++;
                }

                int enumErr = Marshal.GetLastWin32Error();
                if (enumErr != NativeMethods.ERROR_NO_MORE_ITEMS)
                    Logger.Log($"[DeviceScanner] SetupDiEnumDeviceInfo berhenti, error={enumErr}");

                Logger.Log($"[DeviceScanner] Ditemukan {devices.Count} perangkat.");
            }
            finally
            {
                NativeMethods.SetupDiDestroyDeviceInfoList(hDevInfo);
            }

            return devices;
        }

        private static string? ReadInstanceId(IntPtr hDevInfo, ref NativeMethods.SP_DEVINFO_DATA data)
        {
            var sb = new StringBuilder(1024);
            int required = 0;
            if (NativeMethods.SetupDiGetDeviceInstanceIdW(hDevInfo, ref data, sb, sb.Capacity, out required))
                return sb.ToString();
            return $"DEV_{data.devInst}";
        }

        private static string? ReadRegistryString(
            IntPtr hDevInfo, ref NativeMethods.SP_DEVINFO_DATA data, uint property)
        {
            int required = 0;
            uint regType = 0;

            // Pertama: dapatkan ukuran buffer yang dibutuhkan
            NativeMethods.SetupDiGetDeviceRegistryPropertyW(
                hDevInfo, ref data, property, out regType, Array.Empty<byte>(), 0, out required);
            if (required <= 0) return null;

            var buffer = new byte[required];
            if (!NativeMethods.SetupDiGetDeviceRegistryPropertyW(
                    hDevInfo, ref data, property, out regType, buffer, buffer.Length, out required))
                return null;

            return Encoding.Unicode.GetString(buffer).TrimEnd('\0');
        }
    }
}
