using MDMFixToolClone;
using System.Security.Principal;

ApplicationConfiguration.Initialize();
Application.EnableVisualStyles();
Application.SetCompatibleTextRenderingDefault(false);

// Dialog hak akses: aplikasi perlu administrator untuk menghapus kunci HKLM.
// Manifest sudah meminta UAC saat launch; cek ini sebagai cadangan.
using var identity = WindowsIdentity.GetCurrent();
var principal = new WindowsPrincipal(identity);
if (!principal.IsInRole(WindowsBuiltInRole.Administrator))
{
    MessageBox.Show(
        "Aplikasi ini memerlukan hak Administrator untuk membersihkan registry HKLM.\n" +
        "Klik kanan MDMFixToolClone.exe lalu pilih \"Run as administrator\".",
        "Akses Administrator Diperlukan",
        MessageBoxButtons.OK,
        MessageBoxIcon.Warning);
    return;
}

// Pastikan hanya satu instance berjalan
using var mutex = new Mutex(true, "MDMFixToolClone_Instance", out bool createdNew);
if (!createdNew)
{
    MessageBox.Show("Aplikasi sudah berjalan.", "MDMFixToolClone", MessageBoxButtons.OK, MessageBoxIcon.Information);
    return;
}

Application.Run(new MainForm());
