using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace MDMFixToolClone
{
    public partial class MainForm : Form
    {
        private readonly DeviceScanner _scanner = new();
        private readonly RegistryCleaner _cleaner = new();
        private readonly CertificateChecker _certChecker = new();
        private readonly LicenseManager _license = new();
        private readonly AppSettings _settings = AppSettings.Load();
        private TrayIcon? _tray;

        // UI controls
        private Button btnScan = null!;
        private Button btnFix = null!;
        private Button btnSaveSettings = null!;
        private ListView lvDevices = null!;
        private TextBox txtLog = null!;
        private TextBox txtServerUrl = null!;
        private CheckBox chkAutoScan = null!;
        private CheckBox chkTray = null!;
        private ListBox lstRegistryPaths = null!;
        private TextBox txtNewRegistryPath = null!;
        private Button btnAddPath = null!;
        private Button btnRemovePath = null!;
        private Label lblStatus = null!;
        private ProgressBar pgbProgress = null!;

        public MainForm()
        {
            InitializeComponent();
            ApplySettings();
            CheckLicense();
            if (_settings.AutoScanOnStart)
                _ = Task.Run(() => ScanDevices());
        }

        private void InitializeComponent()
        {
            Text = "MDMFixToolClone - MDM / KG / IT Admin Remove Tool";
            Size = new Size(900, 650);
            MinimumSize = new Size(700, 500);
            StartPosition = FormStartPosition.CenterScreen;

            // ===== Tab Control =====
            var tabControl = new TabControl { Dock = DockStyle.Fill };

            // Tab: Scan & Fix
            var tabScan = new TabPage("Scan & Perbaiki");
            BuildScanTab(tabScan);
            tabControl.TabPages.Add(tabScan);

            // Tab: Pengaturan
            var tabSettings = new TabPage("Pengaturan");
            BuildSettingsTab(tabSettings);
            tabControl.TabPages.Add(tabSettings);

            // Tab: Log
            var tabLog = new TabPage("Log Aktivitas");
            BuildLogTab(tabLog);
            tabControl.TabPages.Add(tabLog);

            Controls.Add(tabControl);

            // Status bar
            lblStatus = new Label
            {
                Dock = DockStyle.Bottom,
                Height = 24,
                Text = "Siap",
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(5, 0, 0, 0)
            };
            Controls.Add(lblStatus);

            pgbProgress = new ProgressBar
            {
                Dock = DockStyle.Bottom,
                Height = 16,
                Visible = false
            };
            Controls.Add(pgbProgress);

            // Tray icon
            if (_settings.ShowTrayIcon)
                _tray = new TrayIcon(this);
        }

        private void BuildScanTab(TabPage tab)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 30));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

            // Device list
            lvDevices = new ListView
            {
                Dock = DockStyle.Fill,
                View = View.Details,
                FullRowSelect = true,
                MultiSelect = false
            };
            lvDevices.Columns.Add("Instance ID", 260);
            lvDevices.Columns.Add("Deskripsi", 240);
            lvDevices.Columns.Add("Kelas", 120);
            lvDevices.Columns.Add("Class GUID", 250);
            lvDevices.Columns.Add("Status", 90);

            var listPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            listPanel.Controls.Add(lvDevices);
            layout.Controls.Add(listPanel, 0, 0);
            layout.SetColumnSpan(listPanel, 2);

            // Buttons
            btnScan = new Button
            {
                Dock = DockStyle.Fill,
                Text = "Scan Perangkat MDM/KG",
                Height = 35,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnScan.Click += (s, e) => _ = ScanDevices();

            btnFix = new Button
            {
                Dock = DockStyle.Fill,
                Text = "Bersihkan Registry Terpilih",
                Height = 35,
                Enabled = false
            };
            btnFix.Click += (s, e) => _ = CleanRegistry();

            var btnPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            btnPanel.Controls.Add(btnScan);
            layout.Controls.Add(btnPanel, 0, 1);
            layout.SetColumnSpan(btnPanel, 2);

            var fixPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            fixPanel.Controls.Add(btnFix);
            layout.Controls.Add(fixPanel, 0, 2);
            layout.SetColumnSpan(fixPanel, 2);

            lvDevices.SelectedIndexChanged += (s, e) =>
            {
                btnFix.Enabled = lvDevices.SelectedItems.Count > 0;
            };

            tab.Controls.Add(layout);
        }

        private void BuildSettingsTab(TabPage tab)
        {
            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 8 };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            // Server URL
            layout.Controls.Add(new Label { Text = "URL Server Aktivasi:", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 0);
            txtServerUrl = new TextBox { Dock = DockStyle.Fill, Text = _settings.ServerUrl ?? string.Empty };
            layout.Controls.Add(txtServerUrl, 1, 0);

            // Auto scan
            chkAutoScan = new CheckBox
            {
                Text = "Scan otomatis saat dibuka",
                Checked = _settings.AutoScanOnStart,
                Dock = DockStyle.Fill
            };
            layout.Controls.Add(chkAutoScan, 0, 1);
            layout.SetColumnSpan(chkAutoScan, 2);

            // Tray icon
            chkTray = new CheckBox
            {
                Text = "Tampilkan icon di system tray",
                Checked = _settings.ShowTrayIcon,
                Dock = DockStyle.Fill
            };
            layout.Controls.Add(chkTray, 0, 2);
            layout.SetColumnSpan(chkTray, 2);

            // Custom registry paths
            layout.Controls.Add(new Label { Text = "Kunci Registry Tambahan (satu per baris):", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft }, 0, 3);
            layout.SetColumnSpan(layout.Controls[^1], 2);

            lstRegistryPaths = new ListBox { Dock = DockStyle.Fill };
            foreach (var p in _settings.CustomRegistryPaths)
                lstRegistryPaths.Items.Add(p);
            layout.Controls.Add(lstRegistryPaths, 0, 4);
            layout.SetColumnSpan(lstRegistryPaths, 2);

            var pathInputPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0, 5, 0, 0) };
            txtNewRegistryPath = new TextBox { Dock = DockStyle.Fill, Width = 300 };
            btnAddPath = new Button { Text = "Tambah", Width = 80 };
            btnRemovePath = new Button { Text = "Hapus", Width = 80 };
            btnAddPath.Click += (s, e) =>
            {
                if (!string.IsNullOrWhiteSpace(txtNewRegistryPath.Text))
                {
                    lstRegistryPaths.Items.Add(txtNewRegistryPath.Text.Trim());
                    txtNewRegistryPath.Clear();
                }
            };
            btnRemovePath.Click += (s, e) =>
            {
                if (lstRegistryPaths.SelectedIndex >= 0)
                    lstRegistryPaths.Items.RemoveAt(lstRegistryPaths.SelectedIndex);
            };
            pathInputPanel.Controls.Add(txtNewRegistryPath);
            pathInputPanel.Controls.Add(btnAddPath);
            pathInputPanel.Controls.Add(btnRemovePath);
            layout.Controls.Add(pathInputPanel, 0, 5);
            layout.SetColumnSpan(pathInputPanel, 2);

            var testPanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10, 5, 10, 0) };
            var btnTestConnection = new Button
            {
                Text = "Uji Koneksi Server",
                Height = 32,
                Dock = DockStyle.Fill
            };
            btnTestConnection.Click += async (s, e) => await TestConnection();
            testPanel.Controls.Add(btnTestConnection);
            layout.Controls.Add(testPanel, 0, 6);
            layout.SetColumnSpan(testPanel, 2);

            btnSaveSettings = new Button
            {
                Text = "Simpan Pengaturan",
                Height = 35,
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 10, FontStyle.Bold)
            };
            btnSaveSettings.Click += (s, e) => SaveSettings();

            var savePanel = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            savePanel.Controls.Add(btnSaveSettings);
            layout.Controls.Add(savePanel, 0, 7);
            layout.SetColumnSpan(savePanel, 2);

            tab.Controls.Add(layout);
        }

        private void BuildLogTab(TabPage tab)
        {
            txtLog = new TextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ReadOnly = true,
                ScrollBars = ScrollBars.Vertical,
                Font = new Font("Consolas", 9),
                BackColor = Color.Black,
                ForeColor = Color.LightGreen
            };
            tab.Controls.Add(txtLog);

            // Redirect logger ke UI
            Logger.LogAdded += (msg) =>
            {
                if (txtLog.InvokeRequired)
                    txtLog.Invoke(new Action(() => AppendLog(msg)));
                else
                    AppendLog(msg);
            };
        }

        private void AppendLog(string message)
        {
            txtLog.AppendText(message + Environment.NewLine);
            txtLog.ScrollToCaret();
        }

        private void ApplySettings()
        {
            txtServerUrl.Text = _settings.ServerUrl ?? string.Empty;
            chkAutoScan.Checked = _settings.AutoScanOnStart;
            chkTray.Checked = _settings.ShowTrayIcon;
        }

        private void SaveSettings()
        {
            _settings.ServerUrl = txtServerUrl.Text.Trim();
            _settings.AutoScanOnStart = chkAutoScan.Checked;
            _settings.ShowTrayIcon = chkTray.Checked;
            _settings.CustomRegistryPaths.Clear();
            foreach (var item in lstRegistryPaths.Items)
                _settings.CustomRegistryPaths.Add(item.ToString()!);

            _settings.Save();
            MessageBox.Show("Pengaturan disimpan.", "MDMFixToolClone", MessageBoxButtons.OK, MessageBoxIcon.Information);
            Logger.Log("[Settings] Konfigurasi disimpan.");
        }

        private async Task TestConnection()
        {
            string url = txtServerUrl.Text.Trim();
            if (string.IsNullOrWhiteSpace(url))
            {
                MessageBox.Show("Isi URL server terlebih dahulu.", "Uji Koneksi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            SetStatus("Menguji koneksi ke server...");
            try
            {
                using var http = new HttpClientWrapper();
                string response = await http.GetAsync(url);
                string ringkas = response.Length > 500 ? response.Substring(0, 500) + "..." : response;
                Logger.Log($"[HTTP] {url} -> {ringkas}");
                MessageBox.Show($"Koneksi berhasil.\n\nRespons:\n{ringkas}", "Uji Koneksi",
                    MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                Logger.Log($"[HTTP] Gagal: {ex.Message}");
                MessageBox.Show($"Koneksi gagal: {ex.Message}", "Uji Koneksi",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetStatus("Siap");
            }
        }

        private void CheckLicense()
        {
            bool licensed = _license.IsLicensed();
            lblStatus.Text = $"Lisensi: {_license.Status} | MachineGuid: {_license.MachineGuid}";
            Logger.Log($"[License] {_license.Status}");

            if (!licensed)
            {
                var aktivasi = MessageBox.Show(
                    $"Lisensi tidak valid: {_license.Status}\n\n" +
                    "Aktivasi MachineGuid mesin ini sekarang?",
                    "Lisensi Tidak Valid", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                if (aktivasi == DialogResult.Yes)
                {
                    string owner = Prompt.ShowDialog("Nama pemilik lisensi:", "Aktivasi Lisensi");
                    if (!string.IsNullOrWhiteSpace(owner) && _license.ActivateThisMachine(owner.Trim()))
                    {
                        MessageBox.Show("Aktivasi berhasil. Silakan buka ulang aplikasi.",
                            "Aktivasi Lisensi", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    }
                }
                Application.Exit();
            }
        }

        private async Task ScanDevices()
        {
            SetStatus("Memindai perangkat...");
            pgbProgress.Visible = true;
            pgbProgress.Style = ProgressBarStyle.Marquee;
            lvDevices.Items.Clear();
            btnScan.Enabled = false;
            btnFix.Enabled = false;

            try
            {
                var devices = await Task.Run(() => _scanner.ScanAllClasses());

                lvDevices.Invoke(() =>
                {
                    foreach (var d in devices)
                    {
                        var item = new ListViewItem(new[]
                        {
                            d.InstanceId ?? "Tidak diketahui",
                            d.Description ?? "-",
                            d.ClassName ?? "-",
                            d.ClassGuid ?? "-",
                            d.IsPresent ? "Ada" : "-"
                        });
                        lvDevices.Items.Add(item);
                    }
                    SetStatus($"Ditemukan {devices.Count} perangkat.");
                    Logger.Log($"[Scan] Selesai: {devices.Count} perangkat.");
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Gagal memindai: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Log($"[Scan] ERROR: {ex.Message}");
            }
            finally
            {
                lvDevices.Invoke(() =>
                {
                    btnScan.Enabled = true;
                    pgbProgress.Visible = false;
                });
                SetStatus("Siap");
            }
        }

        private async Task CleanRegistry()
        {
            var paths = new System.Collections.Generic.List<string>();
            foreach (var p in RegistryCleaner.DefaultMdmRegistryPaths)
                paths.Add(p);
            foreach (var item in lstRegistryPaths.Items)
                paths.Add(item.ToString()!);

            var confirm = MessageBox.Show(
                $"Yakin ingin membersihkan {paths.Count} kunci registry?\nTindakan ini tidak dapat diurungkan.",
                "Konfirmasi", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (confirm != DialogResult.Yes) return;

            SetStatus("Membersihkan registry...");
            pgbProgress.Visible = true;
            pgbProgress.Style = ProgressBarStyle.Marquee;
            btnFix.Enabled = false;

            try
            {
                var result = await Task.Run(() => _cleaner.CleanMultiple(paths));

                var report = $"Hasil pembersihan registry:\n" +
                             $"Total: {result.Total}\n" +
                             $"Dihapus: {result.Successed}\n" +
                             $"Tidak ada: {result.NotFound}\n" +
                             $"Gagal: {result.Failed}\n\n" +
                             string.Join("\n", result.Details);

                MessageBox.Show(report, "Hasil Pembersihan", MessageBoxButtons.OK, MessageBoxIcon.Information);
                Logger.Log($"[Clean] Selesai: {result.Successed}/{result.Total} berhasil.");

                // Cek sertifikat setelah pembersihan
                var certHits = _certChecker.FindMdmCertificates();
                if (certHits.Count == 0)
                {
                    Logger.Log("[Cert] Tidak ada sertifikat MDM terdeteksi.");
                }
                else
                {
                    foreach (var hit in certHits)
                        Logger.Log($"[Cert] {hit.Store} | {hit.Subject} | {hit.MatchedMarker}");
                    MessageBox.Show(
                        $"Ditemukan {certHits.Count} sertifikat terkait MDM.\n" +
                        string.Join("\n", certHits.ConvertAll(h => $"  - {h.Subject} ({h.MatchedMarker})")),
                        "Sertifikat MDM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Gagal membersihkan registry: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Logger.Log($"[Clean] ERROR: {ex.Message}");
            }
            finally
            {
                btnFix.Invoke(() =>
                {
                    btnFix.Enabled = true;
                    pgbProgress.Visible = false;
                });
                SetStatus("Siap");
            }
        }

        private void SetStatus(string text)
        {
            if (lblStatus.InvokeRequired)
                lblStatus.Invoke(new Action(() => SetStatus(text)));
            else
                lblStatus.Text = text;
        }

        public void ShowWindow()
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_settings.ShowTrayIcon && _tray != null)
            {
                e.Cancel = true;
                Hide();
                _tray.ShowBalloon("MDMFixToolClone", "Aplikasi berjalan di latar belakang (system tray).");
            }
            else
            {
                _tray?.Dispose();
                base.OnFormClosing(e);
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                _tray?.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
