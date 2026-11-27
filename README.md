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
| `dist/` | Binary rilis, checksum, dan skrip reassembly |

## Binary rilis

File Windows exe berukuran ~145 MB, jadi dipecah menjadi dua bagian agar masuk batas ukuran file GitHub:

```bash
cd dist
bash reassemble.sh
```

Hasil: `dist/MDMFixToolClone.exe` (PE32 GUI i386, SHA-256 `5a046fe5d371693fc138b2036791a289a8bd506c9af33d8656060d9d2a0c6f90`).

Binary Linux sudah utuh:

```bash
chmod +x dist/MDMFixToolLinux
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
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true \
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
| Windows exe | PE32 GUI i386, 8 sections, hash terverifikasi |
| Linux binary | ELF x86-64 PIE, dijalankan di host — `scan`, `license`, `test` berhasil |
