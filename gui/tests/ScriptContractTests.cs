using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using ClaudeCleanReinstall.Core;
using ClaudeCleanReinstall.UI;
using Xunit;

namespace ClaudeCleanReinstall.Tests
{
    /// <summary>Fails when the script's wording changes and the window would no longer understand it.</summary>
    public class ScriptContractTests
    {
        private static readonly string Script = ResetScript.Load();
        private static readonly ResetOptions Options = new(ResetMode.Download, "", true, false);

        [Fact]
        public void KnowsEveryStep() =>
            Assert.Equal(Find(@"Write-Step '([^']+)'"), ResetScript.Steps.Select(step => step.Heading));

        [Fact]
        public void HasItsOwnWordingForEveryQuestion()
        {
            var prompts = Find(@"Confirm-Action -Prompt '([^']+)'").ToList();
            Assert.Equal(3, prompts.Count);
            Assert.All(prompts, prompt => Assert.NotEqual(prompt, Questions.For(prompt, Options)));
        }

        [Fact]
        public void FindsTheBackupFolder()
        {
            Assert.Contains("\"Backed up $backedUp settings item(s) to: $backupRoot\"", Script);
            Assert.Equal(@"C:\Users\me\Desktop\Claude-Backup-1", ResetScript.FindBackupFolder(@"   [OK] Backed up 2 settings item(s) to: C:\Users\me\Desktop\Claude-Backup-1"));
            Assert.Null(ResetScript.FindBackupFolder("   [OK] No settings found to back up"));
        }

        [Fact]
        public void SaysWhenSettingsAreNotBackedUp() =>
            Assert.Contains("NOT be backed up", Questions.For(ResetScript.ConfirmRemoval, new ResetOptions(ResetMode.Download, "", false, false)));

        private static IEnumerable<string> Find(string pattern) =>
            Regex.Matches(Script, pattern).Cast<Match>().Select(match => match.Groups[1].Value);
    }
}
