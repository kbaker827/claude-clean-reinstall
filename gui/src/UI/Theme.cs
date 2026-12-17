using System;
using System.Drawing;
using System.Windows.Forms;
using ClaudeCleanReinstall.Core;

namespace ClaudeCleanReinstall.UI
{
    /// <summary>Shared colors, fonts and control builders.</summary>
    internal static class Theme
    {
        public static readonly Color Ink = Color.FromArgb(27, 38, 54);
        public static readonly Color Paper = Color.FromArgb(246, 244, 239);
        public static readonly Color Accent = Color.FromArgb(14, 102, 102);
        public static readonly Color AccentHover = Color.FromArgb(10, 82, 82);
        public static readonly Color Muted = Color.FromArgb(90, 96, 106);
        public static readonly Color FailureText = Color.FromArgb(168, 32, 24);
        public static readonly Color WarningText = Color.FromArgb(128, 78, 0);
        public static readonly Font Body = new("Segoe UI", 9.5f);
        public static readonly Font Strong = new("Segoe UI Semibold", 9.5f);
        public static readonly Font Heading = new("Segoe UI Semibold", 12f);
        public static readonly Font Title = new("Segoe UI Semibold", 17f);
        public static readonly Font Log = new("Consolas", 9.5f);

        public static Icon LoadIcon()
        {
            using var stream = typeof(Theme).Assembly.GetManifestResourceStream("icon.ico")!;
            return new Icon(stream);
        }

        public static Color For(OutcomeKind kind) => kind switch
        {
            OutcomeKind.Failure => FailureText,
            OutcomeKind.Warning => WarningText,
            _ => Accent,
        };

        /// <summary>The script's console colors, adjusted to be readable on the dark log.</summary>
        public static Color ForLog(ConsoleColor color) => color switch
        {
            ConsoleColor.Cyan => Color.FromArgb(110, 205, 215),
            ConsoleColor.Green => Color.FromArgb(140, 210, 150),
            ConsoleColor.Yellow => Color.FromArgb(245, 205, 110),
            ConsoleColor.Red => Color.FromArgb(255, 145, 135),
            _ => Color.FromArgb(225, 228, 232),
        };

        public static Button MakeButton(string text, bool isPrimary = false)
        {
            var button = new Button
            {
                Text = text,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = isPrimary ? new Padding(16, 7, 16, 7) : new Padding(9, 4, 9, 4),
                Margin = new Padding(0, 0, 8, 0),
                FlatStyle = FlatStyle.Flat,
                Font = isPrimary ? Strong : Body,
                BackColor = isPrimary ? Accent : Color.White,
                ForeColor = isPrimary ? Color.White : Ink,
                Anchor = AnchorStyles.Left,
            };
            button.FlatAppearance.BorderColor = isPrimary ? Accent : Color.FromArgb(176, 178, 182);
            button.FlatAppearance.MouseOverBackColor = isPrimary ? AccentHover : Color.FromArgb(232, 240, 239);
            button.EnabledChanged += (_, _) =>
                button.BackColor = !isPrimary ? Color.White : button.Enabled ? Accent : Color.FromArgb(205, 208, 211);
            return button;
        }

        public static Label MakeLabel(string text, Font font, Color color, int bottomMargin = 4) => new()
        {
            Text = text,
            Font = font,
            ForeColor = color,
            AutoSize = true,
            UseMnemonic = false,
            Margin = new Padding(0, 0, 0, bottomMargin),
        };

        public static TableLayoutPanel MakeStack() => new()
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            AutoSize = true,
            Margin = Padding.Empty,
            ColumnStyles = { new ColumnStyle(SizeType.Percent, 100) },
        };
    }
}
