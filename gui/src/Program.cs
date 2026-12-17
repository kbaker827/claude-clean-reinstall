using System;
using System.Windows.Forms;
using ClaudeCleanReinstall.Core;
using ClaudeCleanReinstall.UI;

namespace ClaudeCleanReinstall
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm(ResetScript.Load()));
        }
    }
}
