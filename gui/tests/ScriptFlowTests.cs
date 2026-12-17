using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management.Automation.Language;
using ClaudeCleanReinstall.Core;
using Xunit;

namespace ClaudeCleanReinstall.Tests
{
    /// <summary>Runs the real script from start to finish, with FakeSystem.ps1.txt in place of everything that touches the PC.</summary>
    public sealed class ScriptFlowTests : IDisposable
    {
        private const string EntryPoint = "$exitCode = Invoke-ClaudeReset";

        /// <summary>Commands the tests run for real. They only read, or only touch the fake folders.</summary>
        private static readonly string[] Harmless =
        {
            "Add-Member", "Copy-Item", "ForEach-Object", "Get-Date", "Get-Item", "Import-Module", "Join-Path", "New-Item", "New-Object",
            "Out-Null", "Read-Host", "Resolve-Path", "Select-Object", "Select-String", "Sort-Object", "Test-Path", "Where-Object",
            "Write-Host", "Write-Verbose",
        };

        private static readonly string[] Redirected = { "APPDATA", "LOCALAPPDATA", "TEMP", "CCR_TEST_ROOT", "CCR_TEST_SCENARIO" };

        private readonly string _root = Path.Combine(Path.GetTempPath(), "ccr-" + Guid.NewGuid().ToString("N"));
        private readonly Dictionary<string, string?> _environment =
            Redirected.ToDictionary(name => name, name => (string?)Environment.GetEnvironmentVariable(name));

        public ScriptFlowTests() => Directory.CreateDirectory(_root);

        public void Dispose()
        {
            foreach (var entry in _environment) Environment.SetEnvironmentVariable(entry.Key, entry.Value);
            Directory.Delete(_root, recursive: true);
        }

        [Fact]
        public void ReinstallRunsEveryStepInOrder()
        {
            var data = Directory.CreateDirectory(Path.Combine(_root, @"Roaming\Claude")).FullName;
            var (code, ui) = Run("ok", ResetMode.Download);
            Assert.True(code == 0, ui.Log);
            Assert.Equal(ResetScript.Steps.Select(step => step.Id), ui.Steps);
            Assert.Equal(new[] { ResetScript.ConfirmRemoval }, ui.Questions);
            Assert.False(Directory.Exists(data));
            Assert.Contains("FAKE remove Claude_fake", ui.Log);
            Assert.Contains("FAKE start " + Path.Combine(_root, "Claude-Setup-"), ui.Log);
        }

        [Fact]
        public void RemoveOnlyDoesNotDownloadOrInstall()
        {
            var (code, ui) = Run("ok", ResetMode.RemoveOnly, backUp: false);
            Assert.Equal(0, code);
            Assert.Equal(new[] { StepId.Virtualization, StepId.Close, StepId.Uninstall, StepId.CleanUp }, ui.Steps);
            Assert.DoesNotContain("FAKE start", ui.Log);
        }

        [Fact]
        public void UsesTheChosenInstaller()
        {
            var installer = Path.Combine(_root, "Claude Setup (1).exe");
            File.WriteAllText(installer, "");
            var (code, ui) = Run("ok", ResetMode.UseInstaller, installer: installer);
            Assert.Equal(0, code);
            Assert.Contains("FAKE start " + installer, ui.Log);
            Assert.True(File.Exists(installer));
        }

        [Theory]
        [InlineData("ok", false, 1, "Continue?")]
        [InlineData("badsignature", true, 1, "")]
        [InlineData("notadmin", true, 1, "")]
        [InlineData("reboot", false, 3010, "Reboot now?")]
        public void StopsBeforeRemovingAnything(string scenario, bool answer, int expected, string question)
        {
            var (code, ui) = Run(scenario, ResetMode.Download, answer);
            Assert.Equal(expected, code);
            Assert.Equal(question, string.Join(",", ui.Questions));
            Assert.DoesNotContain("FAKE", ui.Log);
        }

        [Fact]
        public void RestartsOnlyAfterYes() => Assert.Contains("FAKE restart", Run("reboot", ResetMode.Download).Ui.Log);

        [Fact]
        public void ReturnsTheInstallersExitCode() => Assert.Equal(5, Run("installfail", ResetMode.Download).Code);

        [Fact]
        public void ReportsAWarningWhenAPackageCannotBeRemoved()
        {
            var (code, ui) = Run("warning", ResetMode.Download);
            Assert.Equal(0, code);
            Assert.Single(ui.Lines, line => ResetScript.IsWarning(line.Text) && line.Text.Contains("package is busy"));
        }

        [Fact]
        public void KeepsGoingWhenBcdeditAndScPrintErrors()
        {
            var (code, ui) = Run("nativeerror", ResetMode.Download);
            Assert.True(code == 0, ui.Log);
            Assert.Contains("[WARN] Could not change hypervisorlaunchtype", ui.Log);
            Assert.Contains("[WARN] Could not remove CoworkVMService (sc.exe exit code 5)", ui.Log);
            Assert.Equal(StepId.Install, ui.Steps.Last());
        }

        private (int Code, RecordingUi Ui) Run(string scenario, ResetMode mode, bool answer = true, string installer = "", bool backUp = true)
        {
            Environment.SetEnvironmentVariable("CCR_TEST_ROOT", _root);
            Environment.SetEnvironmentVariable("CCR_TEST_SCENARIO", scenario);
            var ui = new RecordingUi(answer);
            var code = ScriptRunner.Run(MakeSafeScript(), new ResetOptions(mode, installer, backUp, false).ToParameters(), ui);
            return (code, ui);
        }

        private static string MakeSafeScript()
        {
            var script = ResetScript.Load();
            using var reader = new StreamReader(typeof(ScriptFlowTests).Assembly.GetManifestResourceStream("FakeSystem.ps1.txt")!);
            var fakes = reader.ReadToEnd();

            // Refuse to run if the script starts using a command that has no stand-in.
            var known = Functions(script).Concat(Functions(fakes)).Concat(Harmless);
            var unknown = Commands(script).Except(known, StringComparer.OrdinalIgnoreCase).ToList();
            Assert.True(unknown.Count == 0, "Add these commands to FakeSystem.ps1.txt: " + string.Join(", ", unknown));

            var parts = script.Split(new[] { EntryPoint }, StringSplitOptions.None);
            Assert.Equal(2, parts.Length);
            return parts[0] + fakes + "\n" + EntryPoint + parts[1];
        }

        private static ScriptBlockAst Parse(string script) => Parser.ParseInput(script, out _, out _);

        private static IEnumerable<string> Functions(string script) =>
            Parse(script).FindAll(ast => ast is FunctionDefinitionAst, true).Cast<FunctionDefinitionAst>().Select(function => function.Name);

        private static IEnumerable<string> Commands(string script) =>
            Parse(script).FindAll(ast => ast is CommandAst, true).Cast<CommandAst>()
                .Select(command => command.GetCommandName() ?? command.Extent.Text).Distinct();
    }
}
