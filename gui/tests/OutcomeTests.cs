using ClaudeCleanReinstall.Core;
using Xunit;

namespace ClaudeCleanReinstall.Tests
{
    public class OutcomeTests
    {
        [Theory]
        [InlineData(0, StepId.Install, false, 0, "Success", "Done")]
        [InlineData(0, StepId.Install, false, 1, "Warning", "Finished with 1 warning")]
        [InlineData(0, StepId.CleanUp, false, 2, "Warning", "Finished with 2 warnings")]
        [InlineData(3010, StepId.Virtualization, true, 1, "Warning", "Restart needed")]
        [InlineData(1, StepId.Installer, true, 0, "Warning", "Cancelled")]
        [InlineData(1, null, true, 2, "Warning", "Cancelled")]
        [InlineData(1, null, false, 0, "Failure", "Couldn't start")]
        [InlineData(1, StepId.Installer, false, 0, "Failure", "Couldn't get a safe installer")]
        [InlineData(1, StepId.Uninstall, false, 0, "Failure", "Something went wrong")]
        [InlineData(5, StepId.Install, false, 0, "Failure", "Claude was removed, but the installer didn't finish")]
        [InlineData(3010, StepId.Install, false, 0, "Warning", "Restart needed")]
        public void ExplainsTheExitCode(int code, object? lastStep, bool wasDeclined, int warnings, string kind, string title)
        {
            var outcome = Outcome.From(code, ResetMode.Download, (StepId?)lastStep, wasDeclined, warnings);
            Assert.Equal(kind, outcome.Kind.ToString());
            Assert.Equal(title, outcome.Title);
        }

        [Fact]
        public void DoesNotTellYouToOpenClaudeAfterRemovingIt() =>
            Assert.Equal("Claude Desktop has been removed.", Outcome.From(0, ResetMode.RemoveOnly, StepId.CleanUp, false, 0).Detail);

        [Fact]
        public void DoesNotClaimClaudeIsGoneWhenThereWereWarnings() =>
            Assert.StartsWith("Parts of Claude may still be there.", Outcome.From(0, ResetMode.RemoveOnly, StepId.CleanUp, false, 1).Detail);

        [Fact]
        public void DoesNotSuggestUsingTheInstallerThatWasRejected() =>
            Assert.Equal("Can't use that installer", Outcome.From(1, ResetMode.UseInstaller, StepId.Installer, false, 0).Title);

        [Fact]
        public void NeverPassesForce()
        {
            var parameters = new ResetOptions(ResetMode.RemoveOnly, "x", false, true).ToParameters();
            Assert.Equal(new[] { "EnableHyperV", "SkipBackup", "SkipInstall" }, parameters.Keys);
        }
    }
}
