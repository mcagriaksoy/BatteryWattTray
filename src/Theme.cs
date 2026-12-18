// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;

namespace BatteryWattTray
{
    internal static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(24, 24, 27);
        public static readonly Color BgLift = Color.FromArgb(36, 36, 41);
        public static readonly Color Border = Color.FromArgb(58, 58, 66);
        public static readonly Color BorderHot = Color.FromArgb(92, 92, 104);
        public static readonly Color Text = Color.FromArgb(245, 245, 247);
        public static readonly Color SubText = Color.FromArgb(166, 166, 178);
        public static readonly Color DimText = Color.FromArgb(118, 118, 130);
        public static readonly Color Green = Color.FromArgb(52, 199, 89);
        public static readonly Color Charge = Color.FromArgb(48, 209, 88);
        public static readonly Color Amber = Color.FromArgb(255, 159, 10);
        public static readonly Color Yellow = Color.FromArgb(255, 214, 10);
        public static readonly Color Red = Color.FromArgb(255, 69, 58);
        public static readonly Color Graph = Color.FromArgb(98, 160, 234);
        public static readonly Color TextOnFill = Color.FromArgb(12, 16, 13);

        public static Color ColorFor(double percent, bool charging)
        {
            if (charging) return Charge;
            if (percent <= 10) return Red;
            if (percent <= 20) return Amber;
            if (percent <= 40) return Yellow;
            return Green;
        }

        public static Color WithAlpha(Color c, int alpha)
        {
            if (alpha < 0) alpha = 0;
            if (alpha > 255) alpha = 255;
            return Color.FromArgb(alpha, c.R, c.G, c.B);
        }

        public static Color Mix(Color a, Color b, float t)
        {
            if (t < 0f) t = 0f;
            if (t > 1f) t = 1f;
            return Color.FromArgb(
                (int)Math.Round(a.A + (b.A - a.A) * t),
                (int)Math.Round(a.R + (b.R - a.R) * t),
                (int)Math.Round(a.G + (b.G - a.G) * t),
                (int)Math.Round(a.B + (b.B - a.B) * t));
        }

        public static Color Lighten(Color c, float amount) { return Mix(c, Color.White, amount); }
        public static Color Darken(Color c, float amount) { return Mix(c, Color.Black, amount); }
    }
}
