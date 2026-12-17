using System;
using System.Collections.Generic;
using System.Security.Principal;
using ClaudeCleanReinstall.Core;
using Xunit;

namespace ClaudeCleanReinstall.Tests
{
    public class ScriptRunnerTests
    {
        private static readonly Dictionary<string, object> NoParameters = new();

        [Fact]
        public void SendsWriteHostLinesWithTheirColors()
        {
            var ui = new RecordingUi();
            ScriptRunner.Run("Write-Host \"`n>> Hi\" -ForegroundColor Cyan; Write-Host 'a' -NoNewline; Write-Host 'b'; $exitCode = 0", NoParameters, ui);
            Assert.Equal(new[] { ("", ConsoleColor.Cyan), (">> Hi", ConsoleColor.Cyan), ("ab", ConsoleColor.Gray) }, ui.Lines);
        }

        [Theory]
        [InlineData(true, 10)]
        [InlineData(false, 20)]
        public void AnswersReadHostWithYesOrNo(bool answer, int expected)
        {
            var ui = new RecordingUi(answer);
            var code = ScriptRunner.Run("$exitCode = if ((Read-Host \"`n   Continue? (y/n)\") -match '^\\s*(y|yes)\\s*$') { 10 } else { 20 }", NoParameters, ui);
            Assert.Equal(expected, code);
            Assert.Equal(new[] { "Continue?" }, ui.Questions);
        }

        [Fact]
        public void ReturnsTheLastValueOfExitCode() =>
            Assert.Equal(3010, ScriptRunner.Run("function F { 'noise'; return 3010 }; $exitCode = F", NoParameters, new RecordingUi()));

        [Fact]
        public void PassesParameters()
        {
            var parameters = new Dictionary<string, object> { ["SkipBackup"] = true, ["InstallerPath"] = @"C:\a b\it's $x.exe" };
            var ui = new RecordingUi();
            ScriptRunner.Run("[CmdletBinding()] param([switch]$SkipBackup, [string]$InstallerPath) Write-Host \"$SkipBackup $InstallerPath\"", parameters, ui);
            Assert.Equal(@"True C:\a b\it's $x.exe", ui.Log);
        }

        [Theory]
        [InlineData("throw 'broken'")]
        [InlineData("$ErrorActionPreference = 'Stop'; Get-Item 'C:\\no\\broken'")]
        [InlineData("this is ( not a script # broken")]
        public void ReportsAScriptThatCrashes(string script)
        {
            var ui = new RecordingUi();
            Assert.Equal(1, ScriptRunner.Run(script, NoParameters, ui));
            Assert.Contains("[FAIL]", ui.Log);
        }

        [Theory]
        [InlineData("try { Get-Item 'C:\\no' -ErrorAction Stop } catch { Write-Host 'handled' }")]
        [InlineData("function F { $ErrorActionPreference = 'Stop'; try { Get-Item 'C:\\no' } catch { Write-Host 'handled' } }; F")]
        [InlineData("$ErrorActionPreference = 'Stop'; function G { Get-Item 'C:\\no' }; try { G } catch { Write-Host 'handled' }")]
        [InlineData("Get-Item 'C:\\no' -ErrorAction SilentlyContinue; Write-Host 'handled'")]
        public void DoesNotReportErrorsTheScriptHandled(string script)
        {
            var ui = new RecordingUi();
            ScriptRunner.Run(script, NoParameters, ui);
            Assert.Equal("handled", ui.Log);
        }

        [Fact]
        public void ReportsErrorsTheScriptIgnored()
        {
            var ui = new RecordingUi();
            ScriptRunner.Run("Get-Item 'C:\\no-such-item'", NoParameters, ui);
            Assert.Contains("[FAIL]", ui.Log);
        }

        [Fact]
        public void TreatsAMissingExitCodeAsFailure() =>
            Assert.Equal(1, ScriptRunner.Run("$null", NoParameters, new RecordingUi()));

        [Fact]
        public void LoadsTheWindowsModulesTheScriptNeeds()
        {
            var ui = new RecordingUi();
            var code = ScriptRunner.Run(@"
                foreach ($name in 'Get-AppxPackage', 'Get-WindowsOptionalFeature', 'Get-CimInstance', 'Get-AuthenticodeSignature') {
                    $command = Get-Command $name -ErrorAction Stop
                    Write-Host ""$($command.Source) $($PSVersionTable.PSVersion.Major)""
                }
                $null = Get-AppxPackage -Name 'NoSuchPackage'
                $exitCode = 0", NoParameters, ui);
            Assert.True(code == 0, ui.Log);
            Assert.Equal("Appx 5\nDism 5\nCimCmdlets 5\nMicrosoft.PowerShell.Security 5", ui.Log);
        }

        /// <summary>Read-only. These cmdlets need admin rights, which GitHub's build machines have.</summary>
        [Fact]
        public void ReadsWindowsFeaturesWhenElevated()
        {
            using var identity = WindowsIdentity.GetCurrent();
            if (!new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator)) return;

            var ui = new RecordingUi();
            var code = ScriptRunner.Run(@"
                $ErrorActionPreference = 'Stop'
                Write-Host (Get-WindowsOptionalFeature -Online -FeatureName VirtualMachinePlatform).FeatureName
                $null = @(Get-AppxProvisionedPackage -Online)
                $null = & bcdedit.exe /enum '{current}'
                $exitCode = $LASTEXITCODE", NoParameters, ui);
            Assert.True(code == 0, ui.Log);
            Assert.Equal("VirtualMachinePlatform", ui.Log);
        }
    }
}
