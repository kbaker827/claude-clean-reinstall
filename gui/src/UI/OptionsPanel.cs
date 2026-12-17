using System;
using System.IO;
using System.Windows.Forms;
using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.UI
{
    /// <summary>The script's options as radio buttons and check boxes.</summary>
    internal sealed class OptionsPanel : UserControl
    {
        private readonly RadioButton _download = MakeRadio("&Reinstall with the latest version");
        private readonly RadioButton _useFile = MakeRadio("Reinstall with an &installer I downloaded");
        private readonly RadioButton _removeOnly = MakeRadio("Re&move Claude only");
        private readonly CheckBox _backUp = MakeCheck("&Back up my MCP and extension settings");
        private readonly CheckBox _hyperV = MakeCheck("Also turn on full &Hyper-V (Cowork doesn't need it)");
        private readonly TextBox _path = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AccessibleName = "Installer file",
            Margin = new Padding(0, 4, 8, 0),
        };
        private readonly Button _browse = Theme.MakeButton("Br&owse...");

        public OptionsPanel()
        {
            AutoSize = true;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            _download.Checked = true;
            _backUp.Checked = true;

            var file = new TableLayoutPanel
            {
                AutoSize = true,
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                Margin = new Padding(20, 0, 0, 6),
                ColumnStyles = { new ColumnStyle(SizeType.Percent, 100), new ColumnStyle(SizeType.AutoSize) },
            };
            _browse.Margin = Padding.Empty;
            file.Controls.Add(_path, 0, 0);
            file.Controls.Add(_browse, 1, 0);

            var stack = Theme.MakeStack();
            stack.Controls.AddRange(new Control[] { _download, _useFile, file, _removeOnly, _backUp, _hyperV });
            _backUp.Margin = new Padding(0, 12, 0, 4);
            Controls.Add(stack);

            foreach (var radio in new[] { _download, _useFile, _removeOnly })
                radio.CheckedChanged += (_, _) => Refresh(radio);
            _backUp.CheckedChanged += (_, _) => Changed?.Invoke(this, EventArgs.Empty);
            _browse.Click += (_, _) => Browse();
            _browse.Enabled = false;
        }

        public event EventHandler? Changed;

        public bool IsComplete => !_useFile.Checked || File.Exists(_path.Text);

        public ResetOptions Options => new(
            _useFile.Checked ? ResetMode.UseInstaller : _removeOnly.Checked ? ResetMode.RemoveOnly : ResetMode.Download,
            _path.Text,
            _backUp.Checked,
            _hyperV.Checked);

        private void Refresh(RadioButton radio)
        {
            if (!radio.Checked) return;
            _browse.Enabled = _useFile.Checked;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private void Browse()
        {
            using var dialog = new OpenFileDialog
            {
                Title = "Choose the Claude installer",
                Filter = "Installers (*.exe)|*.exe",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            _path.Text = dialog.FileName;
            Changed?.Invoke(this, EventArgs.Empty);
        }

        private static RadioButton MakeRadio(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4),
        };

        private static CheckBox MakeCheck(string text) => new()
        {
            Text = text,
            AutoSize = true,
            Margin = new Padding(0, 0, 0, 4),
        };
    }
}
