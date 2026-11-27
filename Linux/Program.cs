using System.Net.Http;
using System.Text.Json;

namespace MDMFixToolLinux;

internal static class Program
{
    private static AppConfig _config = ConfigStore.Load();
    private static List<Finding> _lastFindings = new();
    private static readonly LicenseService License = new();

    private static int Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        try { Console.Title = "MDMFixTool Linux"; } catch { /* tidak didukung di beberapa terminal */ }

        AppLogger.Log("MDMFixTool Linux dimulai");
        License.Check();

        if (args.Length > 0)
        {
            switch (args[0].ToLowerInvariant())
            {
                case "scan": DoScan(); return 0;
                case "test": DoConnection(); return 0;
                case "license": Console.WriteLine(License.Status); return 0;
                case "log": AppLogger.Print(); return 0;
                case "clean": DoScan(); DoClean(); return 0;
            }
        }

        while (true)
        {
            Console.WriteLine();
            Console.WriteLine("=== MDMFixTool Linux ===");
            Console.WriteLine($"Lisensi : {License.Status}");
            Console.WriteLine($"Server  : {_config.ServerUrl}");
            Console.WriteLine("1. Scan artefak MDM");
            Console.WriteLine("2. Bersihkan temuan terpilih");
            Console.WriteLine("3. Test koneksi server");
            Console.WriteLine("4. Status / aktivasi lisensi");
            Console.WriteLine("5. Pengaturan");
            Console.WriteLine("6. Tampilkan log");
            Console.WriteLine("7. Keluar");
            Console.Write("Pilih [1-7]: ");
            var choice = Console.ReadLine()?.Trim();
            switch (choice)
            {
                case "1": DoScan(); break;
                case "2": DoClean(); break;
                case "3": DoConnection(); break;
                case "4": DoLicense(); break;
                case "5": DoSettings(); break;
                case "6": AppLogger.Print(); break;
                case "7": AppLogger.Log("Keluar"); return 0;
                default: Console.WriteLine("Pilihan tidak dikenal."); break;
            }
        }
    }

    private static void DoScan()
    {
        Console.WriteLine("Memindai artefak MDM...");
        _lastFindings = Scanner.Scan(_config);
        if (_lastFindings.Count == 0)
        {
            Console.WriteLine("Tidak ada temuan.");
            AppLogger.Log("Scan selesai: 0 temuan");
            return;
        }

        Console.WriteLine($"Ditemukan {_lastFindings.Count} artefak:");
        for (var i = 0; i < _lastFindings.Count; i++)
        {
            var f = _lastFindings[i];
            Console.WriteLine($"[{i + 1}] {(f.Selected ? "x" : " ")} {f.Kind}: {f.Path}");
            Console.WriteLine($"    {f.Detail}");
        }
        AppLogger.Log($"Scan selesai: {_lastFindings.Count} temuan");
    }

    private static void DoClean()
    {
        if (_lastFindings.Count == 0)
        {
            Console.WriteLine("Jalankan scan dulu.");
            return;
        }

        Console.Write("Pilih nomor temuan dipisah koma, atau 'all' untuk semua: ");
        var input = Console.ReadLine()?.Trim() ?? "";
        var targets = new List<Finding>();
        if (input.Equals("all", StringComparison.OrdinalIgnoreCase))
        {
            targets.AddRange(_lastFindings.Where(f => f.Selected));
        }
        else
        {
            foreach (var part in input.Split(',', StringSplitOptions.RemoveEmptyEntries))
            {
                if (int.TryParse(part.Trim(), out var n) && n >= 1 && n <= _lastFindings.Count)
                    targets.Add(_lastFindings[n - 1]);
            }
        }

        if (targets.Count == 0)
        {
            Console.WriteLine("Tidak ada temuan dipilih.");
            return;
        }

        Console.Write($"Hapus {targets.Count} artefak? [y/N]: ");
        var answer = Console.ReadLine()?.Trim();
        if (answer?.Equals("y", StringComparison.OrdinalIgnoreCase) != true)
        {
            Console.WriteLine("Dibatalkan.");
            return;
        }

        var cleaned = Cleaner.Clean(targets);
        Console.WriteLine($"{cleaned} artefak berhasil dihapus.");
        AppLogger.Log($"Clean: {cleaned}/{targets.Count} artefak dihapus");
        _lastFindings.RemoveAll(f => f.Status == FindingStatus.Cleaned);
    }

    private static void DoConnection()
    {
        Console.WriteLine($"Menguji koneksi ke {_config.ServerUrl} ...");
        var result = ConnectionTester.Test(_config.ServerUrl).GetAwaiter().GetResult();
        Console.WriteLine(result);
        AppLogger.Log($"Connection test: {result}");
    }

    private static void DoLicense()
    {
        Console.WriteLine($"Status : {License.Status}");
        Console.WriteLine($"Machine ID : {License.MachineId}");
        Console.Write("Aktivasi mesin ini? [y/N]: ");
        if (Console.ReadLine()?.Trim().Equals("y", StringComparison.OrdinalIgnoreCase) != true) return;
        Console.Write("Nama pemilik: ");
        var owner = Console.ReadLine()?.Trim() ?? "";
        Console.WriteLine(License.Activate(owner) ? "Aktivasi berhasil." : "Aktivasi gagal.");
        Console.WriteLine($"Status : {License.Status}");
    }

    private static void DoSettings()
    {
        Console.WriteLine("Pengaturan saat ini:");
        Console.WriteLine($"1. Server URL     : {_config.ServerUrl}");
        Console.WriteLine($"2. Target tambahan: {string.Join(", ", _config.CustomTargets)}");
        Console.WriteLine($"3. Auto scan      : {_config.AutoScanOnStart}");
        Console.WriteLine($"4. Simpan & kembali");
        Console.Write("Pilih [1-4]: ");
        switch (Console.ReadLine()?.Trim())
        {
            case "1":
                Console.Write("Server URL baru: ");
                _config.ServerUrl = Console.ReadLine()?.Trim() ?? _config.ServerUrl;
                break;
            case "2":
                Console.Write("Target tambahan (pisah koma): ");
                _config.CustomTargets = (Console.ReadLine() ?? "")
                    .Split(',', StringSplitOptions.RemoveEmptyEntries)
                    .Select(s => s.Trim()).Where(s => s.Length > 0).ToList();
                break;
            case "3":
                _config.AutoScanOnStart = !_config.AutoScanOnStart;
                Console.WriteLine($"Auto scan = {_config.AutoScanOnStart}");
                break;
            case "4":
                ConfigStore.Save(_config);
                Console.WriteLine("Pengaturan disimpan.");
                return;
        }
        ConfigStore.Save(_config);
    }
}

internal enum FindingKind { File, Directory, Service }
internal enum FindingStatus { Found, Cleaned, Failed }

internal sealed class Finding
{
    public string Id { get; set; } = "";
    public FindingKind Kind { get; set; }
    public string Path { get; set; } = "";
    public string Detail { get; set; } = "";
    public bool Selected { get; set; } = true;
    public FindingStatus Status { get; set; } = FindingStatus.Found;
}

internal sealed class AppConfig
{
    public string ServerUrl { get; set; } = "https://example.invalid/mdmfixtool";
    public List<string> CustomTargets { get; set; } = new();
    public bool AutoScanOnStart { get; set; }
}

internal static class Paths
{
    private static readonly string Root = System.IO.Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".config", "MDMFixToolDesktop");

    public static readonly string ConfigPath = System.IO.Path.Combine(Root, "settings.json");
    public static readonly string LicensePath = System.IO.Path.Combine(Root, "license.json");
    public static readonly string LogPath = System.IO.Path.Combine(Root, "mdmfixtool.log");

    public static void Ensure()
    {
        if (!Directory.Exists(Root)) Directory.CreateDirectory(Root);
    }
}

internal static class ConfigStore
{
    public static AppConfig Load()
    {
        try
        {
            if (File.Exists(Paths.ConfigPath))
                return JsonSerializer.Deserialize<AppConfig>(File.ReadAllText(Paths.ConfigPath)) ?? new AppConfig();
        }
        catch (Exception ex) { AppLogger.Log($"[Config] Gagal membaca: {ex.Message}"); }
        return new AppConfig();
    }

    public static void Save(AppConfig config)
    {
        try
        {
            Paths.Ensure();
            File.WriteAllText(Paths.ConfigPath,
                JsonSerializer.Serialize(config, new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception ex) { AppLogger.Log($"[Config] Gagal menyimpan: {ex.Message}"); }
    }
}

internal static class AppLogger
{
    public static void Log(string message)
    {
        var line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {message}";
        Console.WriteLine(line);
        try
        {
            Paths.Ensure();
            File.AppendAllText(Paths.LogPath, line + Environment.NewLine);
        }
        catch { /* log file opsional */ }
    }

    public static void Print()
    {
        if (!File.Exists(Paths.LogPath)) { Console.WriteLine("Belum ada log."); return; }
        foreach (var line in File.ReadLines(Paths.LogPath).Reverse().Take(200)) Console.WriteLine(line);
    }
}

internal static class Scanner
{
    private static readonly string[] DefaultPatterns =
    {
        "mdm", "intune", "airwatch", "mobileiron", "blackberry", "knox", "workspace.one",
        "manageengine", "fleetdm", "osquery"
    };

    private static readonly string[] ScanRoots =
    {
        "/etc/systemd/system", "/lib/systemd/system", "/etc/opt", "/opt", "/usr/local/lib"
    };

    public static List<Finding> Scan(AppConfig config)
    {
        var patterns = DefaultPatterns.Concat(config.CustomTargets).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var results = new List<Finding>();

        foreach (var root in ScanRoots)
        {
            if (!Directory.Exists(root)) continue;
            try
            {
                foreach (var entry in Directory.EnumerateFileSystemEntries(root, "*", SearchOption.TopDirectoryOnly))
                {
                    var name = System.IO.Path.GetFileName(entry);
                    if (!patterns.Any(p => name.Contains(p, StringComparison.OrdinalIgnoreCase))) continue;
                    var kind = Directory.Exists(entry) ? FindingKind.Directory : FindingKind.File;
                    results.Add(new Finding
                    {
                        Id = entry,
                        Kind = kind,
                        Path = entry,
                        Detail = $"Root: {root} | Pola: {Match(name, patterns)}",
                    });
                }
            }
            catch (Exception ex) { AppLogger.Log($"[Scan] {root}: {ex.Message}"); }
        }

        var machineIdPath = File.Exists("/etc/machine-id") ? "/etc/machine-id" : "/var/lib/dbus/machine-id";
        results.Add(new Finding
        {
            Id = "system:machine-id",
            Kind = FindingKind.File,
            Path = machineIdPath,
            Detail = $"Identitas mesin: {LicenseService.ReadMachineId()} (tidak dihapus)",
            Selected = false,
        });
        return results;
    }

    private static string Match(string name, IEnumerable<string> patterns) =>
        patterns.FirstOrDefault(p => name.Contains(p, StringComparison.OrdinalIgnoreCase)) ?? "-";
}

internal static class Cleaner
{
    public static int Clean(IEnumerable<Finding> findings)
    {
        var count = 0;
        foreach (var f in findings)
        {
            if (!f.Selected || f.Status != FindingStatus.Found) continue;
            try
            {
                if (!File.Exists(f.Path) && !Directory.Exists(f.Path))
                {
                    f.Status = FindingStatus.Failed;
                    continue;
                }
                if (f.Kind == FindingKind.Directory) Directory.Delete(f.Path, true);
                else File.Delete(f.Path);
                f.Status = FindingStatus.Cleaned;
                count++;
                AppLogger.Log($"[Clean] Dihapus: {f.Path}");
            }
            catch (Exception ex)
            {
                f.Status = FindingStatus.Failed;
                AppLogger.Log($"[Clean] Gagal {f.Path}: {ex.Message}");
            }
        }
        return count;
    }
}

internal sealed class LicenseService
{
    public string MachineId { get; } = ReadMachineId();
    public string Status { get; private set; } = "Tidak diperiksa";

    public static string ReadMachineId()
    {
        foreach (var path in new[] { "/etc/machine-id", "/var/lib/dbus/machine-id" })
        {
            try
            {
                var value = File.ReadAllText(path).Trim();
                if (value.Length > 0) return value;
            }
            catch { }
        }
        return Guid.NewGuid().ToString();
    }

    public void Check()
    {
        try
        {
            if (!File.Exists(Paths.LicensePath))
            {
                Paths.Ensure();
                File.WriteAllText(Paths.LicensePath, JsonSerializer.Serialize(new
                {
                    allowedMachineIds = Array.Empty<string>(),
                    owner = "",
                    issuedAt = DateTime.UtcNow.ToString("O"),
                }, new JsonSerializerOptions { WriteIndented = true }));
                Status = "Mode uji coba - template lisensi dibuat";
                AppLogger.Log($"[License] {Status}");
                return;
            }
            using var doc = JsonDocument.Parse(File.ReadAllText(Paths.LicensePath));
            var allowed = doc.RootElement.TryGetProperty("allowedMachineIds", out var a)
                ? a.EnumerateArray().Select(x => x.GetString() ?? "").ToList()
                : new List<string>();
            var owner = doc.RootElement.TryGetProperty("owner", out var o) ? o.GetString() ?? "" : "";
            Status = allowed.Any(x => x.Equals(MachineId, StringComparison.OrdinalIgnoreCase))
                ? $"Terlisensi (pemilik: {owner})"
                : "Machine ID tidak terdaftar";
        }
        catch (Exception ex) { Status = $"Error lisensi: {ex.Message}"; }
        AppLogger.Log($"[License] {Status}");
    }

    public bool Activate(string owner)
    {
        try
        {
            Paths.Ensure();
            List<string> allowed = new();
            if (File.Exists(Paths.LicensePath))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Paths.LicensePath));
                if (doc.RootElement.TryGetProperty("allowedMachineIds", out var a))
                    allowed = a.EnumerateArray().Select(x => x.GetString() ?? "").ToList();
            }
            if (!allowed.Contains(MachineId, StringComparer.OrdinalIgnoreCase)) allowed.Add(MachineId);
            File.WriteAllText(Paths.LicensePath, JsonSerializer.Serialize(new
            {
                allowedMachineIds = allowed,
                owner,
                issuedAt = DateTime.UtcNow.ToString("O"),
            }, new JsonSerializerOptions { WriteIndented = true }));
            Status = $"Mesin terdaftar (pemilik: {owner})";
            AppLogger.Log($"[License] {Status}");
            return true;
        }
        catch (Exception ex)
        {
            Status = $"Gagal aktivasi: {ex.Message}";
            AppLogger.Log($"[License] {Status}");
            return false;
        }
    }
}

internal static class ConnectionTester
{
    public static async Task<string> Test(string url)
    {
        try
        {
            using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(8) };
            var sw = System.Diagnostics.Stopwatch.StartNew();
            using var response = await client.GetAsync(url);
            sw.Stop();
            return $"{(int)response.StatusCode} {response.ReasonPhrase} ({sw.ElapsedMilliseconds} ms)";
        }
        catch (Exception ex) { return $"Gagal: {ex.Message}"; }
    }
}
