# Analisis biner asli — MDMFixTool v1.1.0.1

Artifact: `/home/nday/Unduhan/MDMFixTool_v1.1.0.1.exe`
SHA-256: `e8e7d8e63dde250aa14b697c92985d6926aaee3db8a24a771853c4b3d9f6a1f5`
Ukuran: 189.749.248 byte. PE32, machine 0x14c, GUI subsystem, ImageBase `0x400000`.

## Ringkasan

Biner asli bukan assembly .NET, bukan Go, dan tidak membawa arsip/PE tertanam.
Sekitar 99,8% isi berkas adalah satu section terenkripsi/terkompresi yang memuat
entry point di dalamnya. Kode aplikasi tidak tersedia sebagai x86 plaintext, jadi
dekompilasi statis tidak dapat memulihkan algoritma aslinya tanpa unpacking dinamis
di Windows.

## Layout PE (RVA, bukan VA)

| Section | RVA | VirtualSize | RawPtr | RawSize |
|---|---:|---:|---:|---:|
| `.text` | 0x1000 | 0x569000 | 0 | 0 |
| `.itext` | 0x56b000 | 0x46a4 | 0 | 0 |
| `.data` | 0x570000 | 0x43800 | 0 | 0 |
| `.bss` | 0x5b4000 | 0x1b124 | 0 | 0 |
| `.idata` | 0x5d0000 | 0x442a | 0 | 0 |
| `.didata` | 0x5d7000 | 0xf0a | 0 | 0 |
| `.edata` | 0x5d8000 | 0x73 | 0 | 0 |
| `.tls` | 0x5d9000 | 0x15c | 0 | 0 |
| `.rdata` | 0x5da000 | 0x5d | 0 | 0 |
| `.a3U` | 0x5d8000 | 0xca9006 | 0 | 0 |
| `.)~K` | 0xd080000 | 0x1fc | 0x400 | 0x200 |
| `.zT<` | 0xd084000 | 0xb48ff09 | 0x600 | 0xb48ffc0 |
| `.rsrc` | 0x18514000 | 0x650a3 | 0xb4ffc0 | 0x65140 |

Nama `.text`/`.itext`/`.idata`/`.didata`/`.edata`/`.tls` adalah pola khas
FreePascal/Delphi, tetapi protector mengosongkan raw data semua section itu dan
memindahkan payload ke `.zT<`.

## Bukti protector

- `AddressOfEntryPoint = 0x0d2e862d` (VA `0x0d6e862d`), berada 0x26462d byte di
  dalam `.zT<`, bukan di `.text`.
- Byte pada entry: `e8 73 91 da ff 76 65 72 73 69 6f 6e 2e 64 6c 6c 00 ...`
  dan objdump menghasilkan `aad`, `aas`, `(bad)`, `imul ... 0x6c6c642e` — bukan
  urutan instruksi yang valid.
- Entropi `.zT<` ≈ 8.000 bit/byte pada hampir seluruh 189 MB (23 chunk 8 MB).
- Tidak ada `AddressOfCallBacks` pada direktori TLS (`0x0`), jadi tidak ada TLS
  callback yang bisa mengeksekusi stub sebelum entry point.
- `COM_DESCRIPTOR = 0`, `mscoree.dll` tidak ada, tidak ada record build-info Go.
- Tidak ditemukan tanda tangan MZ/PE/ZIP/7z/RAR/CAB/OLE pada 8 MB pertama `.zT<`.
- String `UPX`/`FSG` yang muncul hanya kemunculan 3 byte acak di data entropi
  tinggi, bukan header packer.

## Kawasan menarik

### Awal `.zT<` (file `0x600`, VA `0x0d484000`)

Ada ~0x70 byte kode x86 yang tampak seperti loop dekripsi 16-bit:
`movzx ax, byte [edi]` → transformasi → `mov word [edi], ax` → `add edi,2`
→ `jmp esi` (`ff e6`). Namun entry point resmi tidak mengarah ke sini, jadi
hubungan keduanya belum terbukti.

### Tabel 32-byte di file `0x670` (VA `0x0d484070`)

Record 32 byte berulang. Contoh record pertama:

```
0d413cf2  005d51c0  005d51f8  0d08422c
005d54e0  005d5620  00000000  00000100
```

Field 0 dan 3 mengarah ke alamat di dalam blob; field 1, 2, 4, 5 mengarah ke
rentang virtual-only yang kemungkinan diisi saat runtime. Tabel ini tidak
mengandung string DLL/API yang bisa dibaca langsung.

### `.)~K` (file `0x400`)

Tabel 14 pointer 32-bit, semuanya dalam rentang `0x0d09xxxx`–`0x184exxxx`,
yaitu ke dalam section virtual/.zT<. Sisanya zero.

### Resource

Hanya `MAINICON` (8 ukuran), `VS_VERSION_INFO`, dan manifest aplikasi. Tidak ada
dialog/template/string table, jadi UI dibuat di runtime.

`VS_VERSION_INFO`:
- FileDescription: `MDMFixTool - MDM / KG / IT Admin Remove Tool`
- FileVersion / ProductVersion: `1.1.0.1`
- InternalName / OriginalFilename: `MDMFixTool.exe`
- CompanyName / ProductName / ProgramID: `MDMFixTool`
- Translation: `040904E4`

Manifest meminta DPI awareness `true/pm` dan `PerMonitorV2`.

## Import yang terlihat pada outer IAT

`SetupDiGetClassDevsW`, `RegSetValueExW`, `RegDeleteKeyExW`, `IsEqualGUID`,
`GetVersionExW`, `Shell_NotifyIconW`, `MoveWindow`, `GetOpenFileNameW`,
`DocumentPropertiesW`, `WinHttpGetIEProxyConfigForCurrentUser`,
`CertFindCertificateInStore`, `CertDuplicateCertificateContext`,
`CertFreeCertificateContext`, `RegOpenKeyExW`, `RegQueryValueExW`,
`CreateFileW`, `RegCloseKey`, `GetLastError`, dll.

Karena import ini terlalu spesifik untuk sekadar stub packer, kemungkinan besar
ini adalah import aplikasi asli yang dipertahankan.

## Status analisis Ghidra

Percobaan pertama gagal karena `Reference Refinement` bukan nama analyzer yang
valid untuk program ini — pre-script Ghidra menolaknya sebelum import.
Percobaan kedua memakai daftar analyzer yang lebih pendek dan timeout 40 menit;
hasilnya akan dicatat di sini setelah selesai.

## Hubungan dengan clone

Clone dibangun dari bukti statis di atas, bukan dari dekompilasi kode asli:
lihat `MainForm.cs`, `DeviceScanner.cs`, `RegistryCleaner.cs`,
`CertificateChecker.cs`, `LicenseManager.cs`, `HttpClientWrapper.cs`,
`TrayIcon.cs`, `NativeMethods.cs`. Paritasnya bersifat struktural dan
perilaku-level, bukan byte-for-byte atau kesetian algoritma penuh.
