// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Threading;
using System.Windows.Forms;

namespace BatteryWattTray
{
    public static class Program
    {
        /// <summary>Set by run.ps1 when the app is hosted in PowerShell (Smart App Control friendly launch).</summary>
        public static string LauncherScript = "";

        [STAThread]
        public static void Main(string[] args)
        {
            if (args != null && args.Length >= 1 && args[0] == "--preview")
            {
                Preview.Run(args.Length >= 2 ? args[1] : "preview");
                return;
            }

            bool created;
            using (Mutex mutex = new Mutex(true, "Local\\BatteryWattTray_SingleInstance", out created))
            {
                if (!created) return;
                try { Native.SetProcessDPIAware(); } catch { }
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                Application.ThreadException += delegate(object s, ThreadExceptionEventArgs e) { };
                Application.Run(new AppContext());
            }
        }
    }
}
