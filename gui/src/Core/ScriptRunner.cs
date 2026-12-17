using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management.Automation;
using System.Management.Automation.Runspaces;
using Microsoft.PowerShell;

namespace ClaudeCleanReinstall.Core
{
    /// <summary>Receives the script's output and answers its yes/no questions.</summary>
    internal interface IScriptUi
    {
        void WriteLine(string text, ConsoleColor color);
        bool Confirm(string prompt);
    }

    /// <summary>
    /// Runs the script inside this process with the Windows PowerShell 5.1 engine. Nothing is
    /// written to disk, so no other program can change the script before it runs as administrator.
    /// </summary>
    internal static class ScriptRunner
    {
        public const int FailureCode = 1;

        /// <summary>Blocks until the script ends and returns its exit code.</summary>
        public static int Run(string script, IReadOnlyDictionary<string, object> parameters, IScriptUi ui)
        {
            var host = new ScriptHost(ui);
            try
            {
                var state = InitialSessionState.CreateDefault();
                state.ExecutionPolicy = ExecutionPolicy.Bypass;
                using var runspace = RunspaceFactory.CreateRunspace(host, state);
                runspace.ThreadOptions = PSThreadOptions.UseCurrentThread;
                runspace.Open();
                UseOnlySystemModules();

                using var shell = PowerShell.Create();
                shell.Runspace = runspace;
                shell.AddScript(script, useLocalScope: false);
                foreach (var parameter in parameters) shell.AddParameter(parameter.Key, parameter.Value);
                shell.Streams.Error.DataAdded += (_, e) => ui.WriteLine($"   [FAIL] {shell.Streams.Error[e.Index]}", ConsoleColor.Red);
                shell.Invoke();
                return ReadExitCode(runspace);
            }
            catch (RuntimeException error)
            {
                ui.WriteLine($"   [FAIL] {error.Message}", ConsoleColor.Red);
                return FailureCode;
            }
            finally
            {
                host.Flush();
            }
        }

        /// <summary>
        /// Leaves out the user's own module folder, which any program running as the user can
        /// write to, and any PowerShell 7 folders, whose modules do not load in 5.1.
        /// </summary>
        private static void UseOnlySystemModules()
        {
            var folders = new[]
            {
                Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\Modules"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"WindowsPowerShell\Modules"),
            };
            Environment.SetEnvironmentVariable("PSModulePath", string.Join(";", folders));
        }

        /// <summary>The script leaves its result in $exitCode when it isn't run as a .ps1 file.</summary>
        private static int ReadExitCode(Runspace runspace)
        {
            var value = runspace.SessionStateProxy.GetVariable("exitCode");
            if (value is PSObject wrapped) value = wrapped.BaseObject;
            if (value is IEnumerable<object> values) value = values.LastOrDefault();
            if (value is PSObject last) value = last.BaseObject;
            return value is int code ? code : FailureCode;
        }
    }
}
