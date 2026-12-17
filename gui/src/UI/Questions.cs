using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.UI
{
    /// <summary>The wording of the script's questions when they are shown as a dialog.</summary>
    internal static class Questions
    {
        public static string For(string prompt, ResetOptions options) => prompt switch
        {
            ResetScript.ConfirmRemoval =>
                "This uninstalls Claude Desktop and deletes its data on this PC, including Cowork tasks and their files.\n\n" +
                "Your chats are kept because they sync from your account. " +
                (options.BackUpSettings
                    ? "Your MCP and extension settings will be copied to your Desktop first."
                    : "Your MCP and extension settings will NOT be backed up.") +
                "\n\nRemove Claude Desktop now?",
            ResetScript.ConfirmOtherAccount =>
                "This app is running under a different Windows account from the one that's signed in. " +
                "It will only clean up Claude's data and settings for the account it's running under.\n\n" +
                "Continue anyway?",
            ResetScript.ConfirmRestart =>
                "Windows needs to restart to finish turning on virtualization. Claude hasn't been removed yet.\n\n" +
                "Save your work first. After the restart, open this app again to finish.\n\n" +
                "Restart now?",
            _ => prompt,
        };
    }
}
