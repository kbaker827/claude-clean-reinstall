using System;
using System.Collections.Generic;
using System.Linq;
using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.Tests
{
    internal sealed class RecordingUi : IScriptUi
    {
        private readonly bool _answer;

        public RecordingUi(bool answer = true) => _answer = answer;

        public List<(string Text, ConsoleColor Color)> Lines { get; } = new();
        public List<string> Questions { get; } = new();
        public string Log => string.Join("\n", Lines.Select(line => line.Text));

        public IEnumerable<StepId> Steps => Lines.Select(line => ResetScript.FindStep(line.Text)).Where(id => id != null).Select(id => id!.Value);

        public void WriteLine(string text, ConsoleColor color) => Lines.Add((text, color));

        public bool Confirm(string prompt)
        {
            Questions.Add(prompt);
            return _answer;
        }
    }
}
