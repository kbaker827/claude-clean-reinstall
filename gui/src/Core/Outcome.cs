namespace ClaudeCleanReinstall.Core
{
    internal enum OutcomeKind { Success, Warning, Failure }

    /// <summary>Turns the script's exit code into the message shown when it ends.</summary>
    internal sealed class Outcome
    {
        private const int SuccessCode = 0;
        private const int RestartCode = 3010;

        // This app runs as administrator, so a Claude window the installer opened does too.
        private const string OpenClaude = "If Claude opened by itself, close it. Then open it from the Start menu.";

        private Outcome(OutcomeKind kind, string title, string detail)
        {
            Kind = kind;
            Title = title;
            Detail = detail;
        }

        public OutcomeKind Kind { get; }
        public string Title { get; }
        public string Detail { get; }

        public static Outcome From(int exitCode, ResetMode mode, StepId? lastStep, bool wasDeclined, int warnings)
        {
            if (exitCode == SuccessCode) return Finished(mode, warnings);
            if (exitCode == RestartCode && lastStep == StepId.Virtualization)
                return new Outcome(OutcomeKind.Warning, "Restart needed",
                    "Nothing was removed. Use Restart, not Shut down, then open this app again to finish.");
            if (wasDeclined)
                return new Outcome(OutcomeKind.Warning, "Cancelled", "Nothing was removed.");

            return lastStep switch
            {
                StepId.Installer when mode == ResetMode.UseInstaller => new Outcome(OutcomeKind.Failure, "Can't use that installer",
                    "Nothing was removed. It's missing or isn't signed by Anthropic. Download it again from claude.com/download."),
                StepId.Installer => new Outcome(OutcomeKind.Failure, "Couldn't get a safe installer",
                    "Nothing was removed. Download Claude from claude.com/download, then choose \"Use an installer I downloaded\"."),
                StepId.Install when exitCode == RestartCode => new Outcome(OutcomeKind.Warning, "Restart needed",
                    "The installer needs a restart to finish. Restart your PC, then open Claude from the Start menu."),
                StepId.Install => new Outcome(OutcomeKind.Failure, "Claude was removed, but the installer didn't finish",
                    $"It ended with code {exitCode}. Install Claude from claude.com/download."),
                null or StepId.Virtualization => new Outcome(OutcomeKind.Failure, "Couldn't start",
                    "Nothing was removed. The log says why."),
                _ => new Outcome(OutcomeKind.Failure, "Something went wrong",
                    "Claude may be only partly removed. Check the log, then try again."),
            };
        }

        private static Outcome Finished(ResetMode mode, int warnings)
        {
            var next = mode == ResetMode.RemoveOnly ? "Claude Desktop has been removed." : OpenClaude;
            if (warnings == 0) return new Outcome(OutcomeKind.Success, "Done", next);
            var count = warnings == 1 ? "1 warning" : $"{warnings} warnings";
            var detail = mode == ResetMode.RemoveOnly ? "Parts of Claude may still be there." : OpenClaude;
            return new Outcome(OutcomeKind.Warning, $"Finished with {count}", $"{detail} Check the yellow lines in the log.");
        }
    }
}
