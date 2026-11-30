# MDMFixTool Desktop

Aplikasi desktop hasil port/rekonstruksi dari `MDMFixTool_v1.1.0.1.exe`, tersedia dalam dua varian:

- **Windows** — `MDMFixToolClone.exe` (WinForms, .NET 8, self-contained, x86, UAC manifest)
- **Linux** — `MDMFixToolLinux` (console, .NET 8, self-contained, linux-x64)

Analisis biner asli ada di [`ANALYSIS.md`](ANALYSIS.md).

## Struktur

| Path | Isi |
|---|---|
| `Windows/` | Source C# WinForms + csproj + manifest + ikon |
| `Linux/` | Source C# console + csproj |
| `dist/` | Binary rilis utuh (Windows + Linux) dan checksum |

## Binary rilis

Kedua binary tersedia sebagai **satu file utuh** di `dist/` (dikompresi saat publish agar masuk batas ukuran GitHub):

```bash
chmod +x dist/MDMFixToolClone.exe dist/MDMFixToolLinux
cd dist && sha256sum -c SHA256SUMS
```

- `dist/MDMFixToolClone.exe` — PE32 GUI i386, SHA-256 `b13312a77ea0d9448698e46e133e9c3f3b10898c10939e21286a43ab5a6d6411`
- `dist/MDMFixToolLinux` — ELF x86-64, SHA-256 `da9088856374155dfcec53138ba9f4410c6617cd7832c0ead590a2e329296adf`

Contoh menjalankan versi Linux:

```bash
./dist/MDMFixToolLinux scan
./dist/MDMFixToolLinux test
./dist/MDMFixToolLinux license
```

## Build dari source

Windows (butuh Windows SDK targeting; bisa di-build di Linux dengan `EnableWindowsTargeting=true`):

```bash
export PATH="$HOME/.local/dotnet:$PATH"
cd Windows
dotnet publish -c Release -r win-x86 --self-contained true \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true \
  -p:IncludeNativeLibrariesForSelfExtract=true \
  -o ../publish/windows
```

Linux:

```bash
export PATH="$HOME/.local/dotnet:$PATH"
cd Linux
dotnet publish -c Release -r linux-x64 --self-contained true \
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
  -o ../publish/linux
```

## Fitur Windows

- Scan device (SetupAPI), registry (HKLM/HKCU), dan certificate store.
- Pilih temuan lalu hapus kunci registry / sertikat yang terdeteksi.
- Aktivasi lisensi berbasis `MachineGuid`, uji koneksi HTTP, tray icon, logging, pengaturan JSON.
- Meminta hak Administrator via manifest + runtime check.

## Fitur Linux

- Scan artefak MDM di `/etc/systemd/system`, `/lib/systemd/system`, `/etc/opt`, `/opt`, `/usr/local/lib`.
- Target tambahan dari pengaturan; penghapusan artefak terpilih dengan konfirmasi.
- Aktivasi lisensi berbasis `/etc/machine-id`, uji koneksi HTTP, logging, pengaturan JSON di `~/.config/MDMFixToolDesktop`.
- Mode CLI: `scan`, `clean`, `test`, `license`, `log`, atau menu interaktif.

## Status verifikasi

| Artefak | Hasil |
|---|---|
| Windows exe | PE32 GUI i386, 8 sections, single file 64 MB, hash terverifikasi |
| Linux binary | ELF x86-64 PIE, dijalankan di host — `scan`, `license`, `test` berhasil |
