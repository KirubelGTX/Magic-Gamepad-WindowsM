// ModeDialog: startup popup that asks Single or Multi mode.
// Closing it with X quits the app.
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Magic_Gamepad
{
    public static class ModeDialog
    {
        // AskSingleMode: shows popup, true = single, calls Environment.Exit on X.
        public static bool AskSingleMode()
        {
            using (var form = new Form
            {
                Text = "Choose Mode",
                ClientSize = new Size(300, 72),
                StartPosition = FormStartPosition.CenterScreen,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false
            })
            {
                form.Controls.Add(new Button { Text = "Single", DialogResult = DialogResult.Yes, Dock = DockStyle.Top, Height = 36 });
                form.Controls.Add(new Button { Text = "Multi", DialogResult = DialogResult.No, Dock = DockStyle.Bottom, Height = 36 });
                DialogResult result = form.ShowDialog();
                if (result != DialogResult.Yes && result != DialogResult.No) Environment.Exit(0);
                return result == DialogResult.Yes;
            }
        }
    }
}