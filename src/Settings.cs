// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace BatteryWattTray
{
    /// <summary>Simple key=value settings store in %APPDATA%\BatteryWattTray\settings.ini</summary>
    public sealed class Settings
    {
        private readonly object _gate = new object();
        private readonly string _path;
        private readonly Dictionary<string, string> _values = new Dictionary<string, string>();

        public Settings()
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string dir = Path.Combine(roaming, "BatteryWattTray");
            _path = Path.Combine(dir, "settings.ini");
            // One-time migration from the pre-rename "BatteryTrack" settings folder.
            try
            {
                string legacy = Path.Combine(Path.Combine(roaming, "BatteryTrack"), "settings.ini");
                if (!File.Exists(_path) && File.Exists(legacy))
                {
                    Directory.CreateDirectory(dir);
                    File.Copy(legacy, _path);
                }
            }
            catch { }
            Load();
        }

        private void Load()
        {
            try
            {
                if (!File.Exists(_path)) return;
                foreach (string line in File.ReadAllLines(_path))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    _values[line.Substring(0, i).Trim()] = line.Substring(i + 1).Trim();
                }
            }
            catch { }
        }

        public void Save()
        {
            lock (_gate)
            {
                try
                {
                    Directory.CreateDirectory(Path.GetDirectoryName(_path));
                    List<string> lines = new List<string>();
                    foreach (KeyValuePair<string, string> kv in _values) lines.Add(kv.Key + "=" + kv.Value);
                    File.WriteAllLines(_path, lines.ToArray());
                }
                catch { }
            }
        }

        public string Get(string key, string def)
        {
            lock (_gate)
            {
                string v;
                return _values.TryGetValue(key, out v) ? v : def;
            }
        }

        public int GetInt(string key, int def)
        {
            int v;
            return int.TryParse(Get(key, ""), NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        public double GetDouble(string key, double def)
        {
            double v;
            return double.TryParse(Get(key, ""), NumberStyles.Float, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        public bool GetBool(string key, bool def)
        {
            string v = Get(key, "");
            if (v == "1") return true;
            if (v == "0") return false;
            return def;
        }

        public void Set(string key, string value)
        {
            lock (_gate) { _values[key] = value ?? ""; }
        }

        public void SetBool(string key, bool v) { Set(key, v ? "1" : "0"); }
        public void SetInt(string key, int v) { Set(key, v.ToString(CultureInfo.InvariantCulture)); }
        public void SetDouble(string key, double v) { Set(key, v.ToString("R", CultureInfo.InvariantCulture)); }
    }
}
