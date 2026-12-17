using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.UI
{
    /// <summary>Shows how far the script has got.</summary>
    internal sealed class StepList : UserControl
    {
        private readonly Dictionary<StepId, Label> _labels;
        private readonly HashSet<StepId> _withWarnings = new();
        private ResetOptions? _options;

        public StepList()
        {
            AutoSize = true;
            Dock = DockStyle.Fill;
            Margin = Padding.Empty;
            _labels = ResetScript.Steps.ToDictionary(step => step.Id, _ => Theme.MakeLabel("", Theme.Body, Theme.Muted, 5));
            var stack = Theme.MakeStack();
            stack.Controls.AddRange(_labels.Values.Cast<Control>().ToArray());
            Controls.Add(stack);
        }

        public StepId? Current { get; private set; }

        public void Reset(ResetOptions options)
        {
            _options = options;
            _withWarnings.Clear();
            Current = null;
            foreach (var step in ResetScript.Steps) SetWaiting(step);
        }

        public void Start(StepId step)
        {
            CompleteCurrent();
            Current = step;
            Show(step, "\u25B6", Theme.Ink, isStrong: true);
        }

        public void MarkWarning()
        {
            if (Current is { } step) _withWarnings.Add(step);
        }

        /// <param name="isCurrentDone">False when the script stopped partway through the current step.</param>
        public void Finish(bool isCurrentDone)
        {
            if (isCurrentDone) CompleteCurrent();
            else if (Current is { } step) Show(step, "\u2715", Theme.FailureText, isStrong: true);
        }

        private void CompleteCurrent()
        {
            if (Current is not { } step) return;
            if (_withWarnings.Contains(step)) Show(step, "\u26A0", Theme.WarningText, isStrong: false);
            else Show(step, "\u2713", Theme.Accent, isStrong: false);
        }

        private void SetWaiting(ResetStep step)
        {
            var isIncluded = _options?.Includes(step.Id) ?? true;
            Show(step.Id, isIncluded ? "\u25CB" : "\u2013", Theme.Muted, isStrong: false);
            if (!isIncluded) _labels[step.Id].Text += " (skipped)";
        }

        private void Show(StepId id, string mark, System.Drawing.Color color, bool isStrong)
        {
            var label = _labels[id];
            label.Text = $"{mark}  {ResetScript.Steps.First(step => step.Id == id).Label}";
            label.ForeColor = color;
            label.Font = isStrong ? Theme.Strong : Theme.Body;
        }
    }
}
