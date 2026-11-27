using System;
using System.Drawing;
using System.Windows.Forms;

namespace MDMFixToolClone
{
    /// <summary>Dialog input teks sederhana untuk permintaan nilai dari pengguna.</summary>
    public static class Prompt
    {
        public static string ShowDialog(string text, string caption, string defaultValue = "")
        {
            using var form = new Form
            {
                Text = caption,
                Size = new Size(420, 150),
                FormBorderStyle = FormBorderStyle.FixedDialog,
                StartPosition = FormStartPosition.CenterScreen,
                MinimizeBox = false,
                MaximizeBox = false
            };

            var label = new Label
            {
                Text = text,
                Left = 12,
                Top = 16,
                Width = 380
            };

            var input = new TextBox
            {
                Left = 12,
                Top = 42,
                Width = 380,
                Text = defaultValue
            };

            var ok = new Button
            {
                Text = "OK",
                Left = 236,
                Top = 76,
                Width = 80,
                DialogResult = DialogResult.OK
            };

            var cancel = new Button
            {
                Text = "Batal",
                Left = 322,
                Top = 76,
                Width = 80,
                DialogResult = DialogResult.Cancel
            };

            form.Controls.AddRange(new Control[] { label, input, ok, cancel });
            form.AcceptButton = ok;
            form.CancelButton = cancel;

            return form.ShowDialog() == DialogResult.OK ? input.Text : string.Empty;
        }
    }
}
