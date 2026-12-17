using System.Collections.Generic;

namespace ClaudeCleanReinstall.Core
{
    internal enum ResetMode { Download, UseInstaller, RemoveOnly }

    /// <summary>The choices made in the window, and how they map to the script's parameters.</summary>
    internal sealed class ResetOptions
    {
        public ResetOptions(ResetMode mode, string installerPath, bool backUpSettings, bool enableHyperV)
        {
            Mode = mode;
            InstallerPath = installerPath;
            BackUpSettings = backUpSettings;
            EnableHyperV = enableHyperV;
        }

        public ResetMode Mode { get; }
        public string InstallerPath { get; }
        public bool BackUpSettings { get; }
        public bool EnableHyperV { get; }

        /// <summary>-Force is never passed, so the script always asks before it removes anything.</summary>
        public IReadOnlyDictionary<string, object> ToParameters()
        {
            var parameters = new Dictionary<string, object>();
            if (EnableHyperV) parameters.Add("EnableHyperV", true);
            if (!BackUpSettings) parameters.Add("SkipBackup", true);
            if (Mode == ResetMode.RemoveOnly) parameters.Add("SkipInstall", true);
            if (Mode == ResetMode.UseInstaller) parameters.Add("InstallerPath", InstallerPath);
            return parameters;
        }

        public bool Includes(StepId step) => step switch
        {
            StepId.Backup => BackUpSettings,
            StepId.Installer or StepId.Install => Mode != ResetMode.RemoveOnly,
            _ => true,
        };
    }
}
