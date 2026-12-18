// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;

namespace BatteryWattTray
{
    internal static class WidgetRenderer
    {
        /// <summary>Logical widget sizes: Çok küçük, Küçük, Orta, Büyük.</summary>
        public static readonly float[][] Sizes = new float[][]
        {
            new float[] { 48f, 20f },
            new float[] { 52f, 24f },
            new float[] { 68f, 32f },
            new float[] { 88f, 40f }
        };

        public static void Draw(Graphics g, RectangleF b, double percent, bool charging, bool hover, int interior = 0)
        {
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            // Transparent background: only the battery itself is drawn, with a tiny safety margin for AA.
            float m = Math.Max(0.5f, b.Height * 0.02f);
            RectangleF bat = new RectangleF(b.X + m, b.Y + m, b.Width - m * 2f, b.Height - m * 2f);
            Gfx.DrawBattery(g, bat, percent, charging, interior);
            g.Restore(state);
        }
    }
}
