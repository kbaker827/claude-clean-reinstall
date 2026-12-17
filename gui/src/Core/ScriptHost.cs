using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Management.Automation;
using System.Management.Automation.Host;
using System.Security;
using System.Text.RegularExpressions;

namespace ClaudeCleanReinstall.Core
{
    /// <summary>The PowerShell host that sends Write-Host and Read-Host to the window.</summary>
    internal sealed class ScriptHost : PSHost
    {
        private readonly ScriptHostUi _ui;

        public ScriptHost(IScriptUi ui) => _ui = new ScriptHostUi(ui);

        public override string Name => "ClaudeCleanReinstall";
        public override Version Version => typeof(ScriptHost).Assembly.GetName().Version;
        public override Guid InstanceId { get; } = Guid.NewGuid();
        public override CultureInfo CurrentCulture => CultureInfo.CurrentCulture;
        public override CultureInfo CurrentUICulture => CultureInfo.CurrentUICulture;
        public override PSHostUserInterface UI => _ui;

        public void Flush() => _ui.Flush();

        public override void EnterNestedPrompt() => throw new NotSupportedException();
        public override void ExitNestedPrompt() => throw new NotSupportedException();
        public override void NotifyBeginApplication() { }
        public override void NotifyEndApplication() { }
        public override void SetShouldExit(int exitCode) { }
    }

    internal sealed class ScriptHostUi : PSHostUserInterface
    {
        private static readonly Regex AnswerHint = new(@"\s*\(y/n\)\s*$");

        private readonly IScriptUi _ui;
        private string _pending = "";

        public ScriptHostUi(IScriptUi ui) => _ui = ui;

        public override PSHostRawUserInterface RawUI { get; } = new ScriptHostRawUi();

        public override void Write(string value) => Write(ConsoleColor.Gray, ConsoleColor.Black, value);
        public override void WriteLine(string value) => Write(value + "\n");
        public override void WriteLine(ConsoleColor foreground, ConsoleColor background, string value) =>
            Write(foreground, background, value + "\n");

        public override void Write(ConsoleColor foreground, ConsoleColor background, string value)
        {
            var lines = (_pending + value).Replace("\r\n", "\n").Split('\n');
            for (var i = 0; i < lines.Length - 1; i++) _ui.WriteLine(lines[i], foreground);
            _pending = lines[lines.Length - 1];
        }

        public void Flush()
        {
            if (_pending.Length > 0) WriteLine("");
        }

        public override void WriteErrorLine(string value) => WriteLine(ConsoleColor.Red, ConsoleColor.Black, value);
        public override void WriteWarningLine(string value) => WriteLine(ConsoleColor.Yellow, ConsoleColor.Black, $"   [WARN] {value}");
        public override void WriteDebugLine(string value) { }
        public override void WriteVerboseLine(string value) { }
        public override void WriteProgress(long sourceId, ProgressRecord record) { }

        /// <summary>Read-Host with a prompt arrives here. Every question in the script is yes or no.</summary>
        public override Dictionary<string, PSObject> Prompt(string caption, string message, Collection<FieldDescription> descriptions)
        {
            var answers = new Dictionary<string, PSObject>();
            foreach (var field in descriptions) answers[field.Name] = new PSObject(Ask(field.Name));
            return answers;
        }

        private string Ask(string prompt)
        {
            var question = AnswerHint.Replace(prompt, "").Trim();
            var answer = _ui.Confirm(question) ? "y" : "n";
            WriteLine("");
            WriteLine(ConsoleColor.White, ConsoleColor.Black, $"   {question} {(answer == "y" ? "Yes" : "No")}");
            return answer;
        }

        public override string ReadLine() => throw new NotSupportedException("The script asked a question this app can't show.");
        public override SecureString ReadLineAsSecureString() => throw new NotSupportedException();
        public override int PromptForChoice(string caption, string message, Collection<ChoiceDescription> choices, int defaultChoice) =>
            throw new NotSupportedException();
        public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName) =>
            throw new NotSupportedException();
        public override PSCredential PromptForCredential(string caption, string message, string userName, string targetName,
            PSCredentialTypes allowedCredentialTypes, PSCredentialUIOptions options) => throw new NotSupportedException();
    }

    /// <summary>There is no console, so this only reports sizes and colors.</summary>
    internal sealed class ScriptHostRawUi : PSHostRawUserInterface
    {
        private static readonly Size Screen = new(120, 50);

        public override ConsoleColor ForegroundColor { get; set; } = ConsoleColor.Gray;
        public override ConsoleColor BackgroundColor { get; set; } = ConsoleColor.Black;
        public override Size BufferSize { get; set; } = Screen;
        public override Size WindowSize { get; set; } = Screen;
        public override Size MaxWindowSize => Screen;
        public override Size MaxPhysicalWindowSize => Screen;
        public override Coordinates CursorPosition { get; set; }
        public override Coordinates WindowPosition { get; set; }
        public override int CursorSize { get; set; } = 1;
        public override string WindowTitle { get; set; } = "";
        public override bool KeyAvailable => false;

        public override void FlushInputBuffer() { }
        public override KeyInfo ReadKey(ReadKeyOptions options) => throw new NotSupportedException();
        public override BufferCell[,] GetBufferContents(Rectangle rectangle) => throw new NotSupportedException();
        public override void ScrollBufferContents(Rectangle source, Coordinates destination, Rectangle clip, BufferCell fill) { }
        public override void SetBufferContents(Coordinates origin, BufferCell[,] contents) { }
        public override void SetBufferContents(Rectangle rectangle, BufferCell fill) { }
    }
}
