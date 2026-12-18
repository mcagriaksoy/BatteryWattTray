// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using Microsoft.Win32;

namespace BatteryWattTray
{
    internal static class Startup
    {
        private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string ValueName = "BatteryWattTray";

        public static bool IsEnabled()
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, false))
                {
                    if (k == null) return false;
                    string v = k.GetValue(ValueName) as string;
                    return !string.IsNullOrEmpty(v);
                }
            }
            catch { return false; }
        }

        public static void SetEnabled(bool on, string command)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    if (on) k.SetValue(ValueName, command);
                    else k.DeleteValue(ValueName, false);
                }
            }
            catch { }
        }

        /// <summary>Moves a pre-rename Run value (e.g. "BatteryTrack") to the current value name.</summary>
        public static void MigrateLegacy(string legacyValueName, string command)
        {
            try
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                {
                    if (k == null) return;
                    string old = k.GetValue(legacyValueName) as string;
                    if (string.IsNullOrEmpty(old)) return;
                    if (string.IsNullOrEmpty(k.GetValue(ValueName) as string)) k.SetValue(ValueName, command);
                    k.DeleteValue(legacyValueName, false);
                }
            }
            catch { }
        }
    }

    internal sealed class DarkColorTable : ProfessionalColorTable
    {
        private static readonly Color Bg = Color.FromArgb(32, 32, 36);
        private static readonly Color Hot = Color.FromArgb(54, 54, 62);
        private static readonly Color Line = Color.FromArgb(68, 68, 76);

        public override Color ToolStripDropDownBackground { get { return Bg; } }
        public override Color ImageMarginGradientBegin { get { return Bg; } }
        public override Color ImageMarginGradientMiddle { get { return Bg; } }
        public override Color ImageMarginGradientEnd { get { return Bg; } }
        public override Color MenuBorder { get { return Line; } }
        public override Color MenuItemBorder { get { return Hot; } }
        public override Color MenuItemSelected { get { return Hot; } }
        public override Color MenuItemSelectedGradientBegin { get { return Hot; } }
        public override Color MenuItemSelectedGradientEnd { get { return Hot; } }
        public override Color MenuItemPressedGradientBegin { get { return Hot; } }
        public override Color MenuItemPressedGradientEnd { get { return Hot; } }
        public override Color SeparatorDark { get { return Line; } }
        public override Color SeparatorLight { get { return Bg; } }
        public override Color CheckBackground { get { return Hot; } }
        public override Color CheckSelectedBackground { get { return Hot; } }
        public override Color CheckPressedBackground { get { return Hot; } }
    }

    internal sealed class DarkMenuRenderer : ToolStripProfessionalRenderer
    {
        public DarkMenuRenderer() : base(new DarkColorTable()) { RoundedEdges = false; }

        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            if (!e.Item.Enabled) e.TextColor = Theme.DimText;
            else if (e.Item.Selected || e.Item.Pressed) e.TextColor = Color.White;
            else e.TextColor = Theme.Text;
            base.OnRenderItemText(e);
        }

        protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
        {
            Graphics g = e.Graphics;
            Rectangle r = e.ImageRectangle;
            if (r.IsEmpty) r = new Rectangle(4, e.Item.ContentRectangle.Y, 18, e.Item.ContentRectangle.Height);
            SmoothingMode old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (Pen p = new Pen(Theme.Charge, 2f))
            {
                p.StartCap = LineCap.Round;
                p.EndCap = LineCap.Round;
                p.LineJoin = LineJoin.Round;
                float cx = r.X + r.Width / 2f;
                float cy = r.Y + r.Height / 2f;
                g.DrawLines(p, new PointF[]
                {
                    new PointF(cx - 4f, cy), new PointF(cx - 1f, cy + 3f), new PointF(cx + 4.5f, cy - 3.5f)
                });
            }
            g.SmoothingMode = old;
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            Rectangle r = new Rectangle(0, 0, e.AffectedBounds.Width - 1, e.AffectedBounds.Height - 1);
            using (Pen p = new Pen(Color.FromArgb(72, 72, 82), 1f))
                e.Graphics.DrawRectangle(p, r);
        }
    }
}
