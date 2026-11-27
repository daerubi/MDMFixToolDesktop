using System;
using System.Drawing;
using System.Windows.Forms;

namespace MDMFixToolClone
{
    /// <summary>
    /// System tray icon untuk MDMFixToolClone.
    /// </summary>
    public class TrayIcon : IDisposable
    {
        private readonly NotifyIcon _tray;
        private readonly MainForm _mainForm;

        public TrayIcon(MainForm mainForm)
        {
            _mainForm = mainForm;

            _tray = new NotifyIcon
            {
                Icon = new Icon(SystemIcons.Application, 40, 40),
                Visible = true,
                Text = "MDMFixToolClone v1.1.0.1"
            };

            var menu = new ContextMenuStrip();
            menu.Items.Add("Buka Aplikasi", null, (s, e) => _mainForm.ShowWindow());
            menu.Items.Add("-");
            menu.Items.Add("Keluar", null, (s, e) => Application.Exit());
            _tray.ContextMenuStrip = menu;

            _tray.DoubleClick += (s, e) => _mainForm.ShowWindow();
        }

        public void ShowBalloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info)
        {
            _tray.ShowBalloonTip(3000, title, text, icon);
        }

        public void Dispose()
        {
            _tray.Visible = false;
            _tray.Dispose();
        }
    }
}
