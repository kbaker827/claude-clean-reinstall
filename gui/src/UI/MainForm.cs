using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;
using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.UI
{
    internal sealed class MainForm : Form, IScriptUi
    {
        private const string AppName = "Claude Clean Reinstall";
        private const int OptionsWidth = 390;

        private readonly string _script;
        private readonly OptionsPanel _options = new();
        private readonly StepList _steps = new();
        private readonly Button _start = Theme.MakeButton("&Start", isPrimary: true);
        private readonly Button _copyLog = Theme.MakeButton("&Copy log");
        private readonly Button _saveLog = Theme.MakeButton("Sa&ve log...");
        private readonly Button _openBackup = Theme.MakeButton("Open bac&kup folder");
        private readonly Label _statusTitle = Theme.MakeLabel("Ready", Theme.Heading, Theme.Ink, 2);
        private readonly Label _statusDetail = Theme.MakeLabel("You'll be asked before anything is removed.", Theme.Body, Theme.Muted, 10);
        private readonly RichTextBox _log = new()
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Ink,
            ForeColor = Theme.ForLog(ConsoleColor.Gray),
            Font = Theme.Log,
            DetectUrls = false,
            HideSelection = false,
            AccessibleName = "Log",
        };

        private ResetOptions _running;
        private bool _isRunning;
        private bool _wasDeclined;
        private int _warnings;
        private string? _backupFolder;

        public MainForm(string script)
        {
            _script = script;
            _running = _options.Options;
            Text = $"{AppName} {typeof(MainForm).Assembly.GetName().Version.ToString(3)}";
            Icon = Theme.LoadIcon();
            Font = Theme.Body;
            BackColor = Theme.Paper;
            ForeColor = Theme.Ink;
            AutoScaleDimensions = new SizeF(96, 96);
            AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(1060, 640);
            MinimumSize = new Size(900, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BuildLayout();

            _options.Changed += (_, _) => ShowOptions();
            _start.Click += (_, _) => StartScript();
            _copyLog.Click += (_, _) => CopyLog();
            _saveLog.Click += (_, _) => SaveLog();
            _openBackup.Click += (_, _) => OpenBackup();
            ShowOptions();
            ShowLogButtons();
        }

        private void BuildLayout()
        {
            var left = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, Margin = new Padding(0, 0, 24, 0) };
            left.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            left.Controls.Add(Theme.MakeLabel(AppName, Theme.Title, Theme.Ink, 2));
            left.Controls.Add(Theme.MakeLabel("Removes Claude Desktop and its leftovers, then installs it again. " +
                "This often fixes Cowork problems.", Theme.Body, Theme.Muted, 18));
            left.Controls.Add(_options);
            _start.Margin = new Padding(0, 14, 0, 22);
            left.Controls.Add(_start);
            left.Controls.Add(Theme.MakeLabel("Steps", Theme.Heading, Theme.Ink, 6));
            left.Controls.Add(_steps);
            left.Controls.Add(new Panel { Height = 0, Margin = Padding.Empty });

            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 10, 0, 0) };
            buttons.Controls.AddRange(new Control[] { _copyLog, _saveLog, _openBackup });

            var logFrame = new Panel { Dock = DockStyle.Fill, BackColor = Theme.Ink, Padding = new Padding(12), Margin = Padding.Empty };
            logFrame.Controls.Add(_log);

            var right = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = Padding.Empty };
            right.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            right.Controls.Add(_statusTitle);
            right.Controls.Add(_statusDetail);
            right.Controls.Add(logFrame);
            right.Controls.Add(buttons);

            var columns = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(22, 18, 22, 18) };
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, OptionsWidth));
            columns.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            columns.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            columns.Controls.Add(left, 0, 0);
            columns.Controls.Add(right, 1, 0);
            Controls.Add(columns);
        }

        private void ShowOptions()
        {
            _start.Enabled = !_isRunning && _options.IsComplete;
            _start.Text = _options.Options.Mode == ResetMode.RemoveOnly ? "&Start removal" : "&Start reinstall";
            if (!_isRunning) _steps.Reset(_options.Options);
        }

        private void ShowLogButtons()
        {
            _copyLog.Enabled = _saveLog.Enabled = _log.TextLength > 0;
            _openBackup.Visible = _backupFolder != null;
        }

        private void ShowStatus(string title, string detail, Color color)
        {
            _statusTitle.Text = title;
            _statusTitle.ForeColor = color;
            _statusDetail.Text = detail;
        }

        private void StartScript()
        {
            _running = _options.Options;
            _wasDeclined = false;
            _warnings = 0;
            _backupFolder = null;
            _log.Clear();
            _steps.Reset(_running);
            SetRunning(true);
            ShowLogButtons();
            ShowStatus("Working...", "Don't turn off your PC.", Theme.Ink);

            var parameters = _running.ToParameters();
            var thread = new Thread(() =>
            {
                var exitCode = RunScript(parameters);
                OnWindow(() => FinishScript(exitCode));
            })
            { IsBackground = true };
            thread.SetApartmentState(ApartmentState.STA);
            thread.Start();
        }

        private int RunScript(IReadOnlyDictionary<string, object> parameters)
        {
            try
            {
                return ScriptRunner.Run(_script, parameters, this);
            }
            catch (Exception error)
            {
                // Anything left unhandled on this thread would close the app without saying why.
                OnWindow(() => AddLine($"   [FAIL] {error}", ConsoleColor.Red));
                return ScriptRunner.FailureCode;
            }
        }

        private void FinishScript(int exitCode)
        {
            var outcome = Outcome.From(exitCode, _running.Mode, _steps.Current, _wasDeclined, _warnings);
            _steps.Finish(isCurrentDone: outcome.Kind != OutcomeKind.Failure);
            SetRunning(false);
            ShowLogButtons();
            ShowStatus(outcome.Title, outcome.Detail, Theme.For(outcome.Kind));
            Activate();
        }

        private void SetRunning(bool isRunning)
        {
            _isRunning = isRunning;
            _options.Enabled = !isRunning;
            _start.Enabled = !isRunning && _options.IsComplete;
        }

        void IScriptUi.WriteLine(string text, ConsoleColor color) => OnWindow(() => AddLine(text, color));

        bool IScriptUi.Confirm(string prompt)
        {
            var isAccepted = false;
            OnWindow(() => isAccepted = Ask(Questions.For(prompt, _running)));
            if (!isAccepted) _wasDeclined = true;
            return isAccepted;
        }

        private void AddLine(string text, ConsoleColor color)
        {
            if (ResetScript.FindStep(text) is { } step) _steps.Start(step);
            if (ResetScript.IsWarning(text))
            {
                _warnings++;
                _steps.MarkWarning();
            }
            _backupFolder = ResetScript.FindBackupFolder(text) ?? _backupFolder;

            if (_log.TextLength == 0 && text.Length == 0) return;
            _log.SelectionStart = _log.TextLength;
            _log.SelectionColor = Theme.ForLog(color);
            _log.AppendText(text + "\n");
            _log.ScrollToCaret();
        }

        private bool Ask(string question) =>
            MessageBox.Show(this, question, AppName, MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        private void ShowError(string message) =>
            MessageBox.Show(this, message, AppName, MessageBoxButtons.OK, MessageBoxIcon.Error);

        /// <summary>Runs on the window's thread and waits, unless the window has already closed.</summary>
        private void OnWindow(Action action)
        {
            try
            {
                Invoke(action);
            }
            catch (InvalidOperationException) when (IsDisposed || !IsHandleCreated)
            {
                // The user closed the window while the script was running, so the app is exiting.
            }
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (_isRunning && e.CloseReason == CloseReason.UserClosing)
                e.Cancel = !Ask("The script is still running. Closing now could leave Claude only partly removed.\n\nClose anyway?");
            base.OnFormClosing(e);
        }

        private void CopyLog()
        {
            try
            {
                Clipboard.SetText(LogText());
            }
            catch (System.Runtime.InteropServices.ExternalException)
            {
                ShowError("Another program is using the clipboard. Try again.");
            }
        }

        private void SaveLog()
        {
            using var dialog = new SaveFileDialog
            {
                Filter = "Text files (*.txt)|*.txt",
                FileName = $"Claude-Reinstall-Log-{DateTime.Now:yyyyMMdd-HHmmss}.txt",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                File.WriteAllText(dialog.FileName, LogText());
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                ShowError($"Couldn't save the log. {error.Message}");
            }
        }

        private string LogText() => _log.Text.Replace("\n", Environment.NewLine);

        private void OpenBackup()
        {
            if (!Directory.Exists(_backupFolder))
            {
                ShowError($"The backup folder is no longer at {_backupFolder}.");
                return;
            }
            var explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");
            using var process = Process.Start(explorer, $"\"{_backupFolder}\"");
        }
    }
}
