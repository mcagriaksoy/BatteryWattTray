// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;

namespace BatteryWattTray
{
    /// <summary>Two-language UI text table (English default, Turkish optional).</summary>
    internal static class Loc
    {
        public static bool Tr = false;

        public static void Apply(string code)
        {
            Tr = string.Equals(code, "tr", StringComparison.OrdinalIgnoreCase);
        }

        public static string P(string en, string tr)
        {
            return Tr ? tr : en;
        }
    }
}
