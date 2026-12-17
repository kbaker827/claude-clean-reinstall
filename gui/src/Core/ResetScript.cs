using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ClaudeCleanReinstall.Core
{
    internal enum StepId { Virtualization, Installer, Backup, Close, Uninstall, CleanUp, Install }

    internal sealed class ResetStep
    {
        public ResetStep(StepId id, string heading, string label)
        {
            Id = id;
            Heading = heading;
            Label = label;
        }

        public StepId Id { get; }

        /// <summary>The text the script prints after ">> " when the step starts.</summary>
        public string Heading { get; }

        public string Label { get; }
    }

    /// <summary>What the app knows about Reset-ClaudeDesktop.ps1. The tests check this against the script.</summary>
    internal static class ResetScript
    {
        private const string StepMarker = ">> ";
        private const string WarningMarker = "[WARN]";
        private const string BackupMarker = " settings item(s) to: ";

        public const string ConfirmRemoval = "Continue?";
        public const string ConfirmOtherAccount = "Continue anyway?";
        public const string ConfirmRestart = "Reboot now?";

        public static IReadOnlyList<ResetStep> Steps { get; } = new[]
        {
            new ResetStep(StepId.Virtualization, "Checking virtualization support...", "Check virtualization"),
            new ResetStep(StepId.Installer, "Getting the latest Claude Desktop installer...", "Get the installer"),
            new ResetStep(StepId.Backup, "Backing up Claude Desktop settings...", "Back up settings"),
            new ResetStep(StepId.Close, "Closing Claude Desktop...", "Close Claude"),
            new ResetStep(StepId.Uninstall, "Uninstalling Claude Desktop...", "Uninstall Claude"),
            new ResetStep(StepId.CleanUp, "Cleaning up leftover folders...", "Delete leftover files"),
            new ResetStep(StepId.Install, "Running installer...", "Install Claude"),
        };

        public static string Load()
        {
            using var stream = typeof(ResetScript).Assembly.GetManifestResourceStream("Reset-ClaudeDesktop.ps1")
                ?? throw new InvalidOperationException("The reset script is missing from this app.");
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }

        public static StepId? FindStep(string line)
        {
            if (!line.StartsWith(StepMarker, StringComparison.Ordinal)) return null;
            var heading = line.Substring(StepMarker.Length).Trim();
            return Steps.FirstOrDefault(step => step.Heading == heading)?.Id;
        }

        public static bool IsWarning(string line) =>
            line.TrimStart().StartsWith(WarningMarker, StringComparison.Ordinal);

        public static string? FindBackupFolder(string line)
        {
            var index = line.IndexOf(BackupMarker, StringComparison.Ordinal);
            return index < 0 ? null : line.Substring(index + BackupMarker.Length).Trim();
        }
    }
}
