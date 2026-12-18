// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Management;
using System.Threading;
using System.Xml;

namespace BatteryWattTray
{
    public sealed class BatteryReading
    {
        public bool HasBattery;
        public bool AcOnline;
        public bool Charging;
        public bool Discharging;
        public int Percent;
        public double VoltageV;
        public double Watts;
        public double CurrentA;
        public double RemainingWh;
        public double FullWh;
        public double DesignWh;
        public int CycleCount = -1;
        public double TimeRemainingSec = -1;
        public double TimeToFullSec = -1;
        public DateTime Timestamp;
    }

    public sealed class HistoryPoint
    {
        public DateTime Time;
        public double Watts;
        public double Percent;
        public double RemainingWh;
    }

    public sealed class BatteryService : IDisposable
    {
        public const int HistoryWindowMinutes = 15;
        private const int RefreshMs = 2000;

        private readonly object _gate = new object();
        private readonly Settings _settings;
        private readonly List<HistoryPoint> _history = new List<HistoryPoint>();
        private BatteryReading _latest;
        private Thread _worker;
        private volatile bool _stop;
        private double _designMwh;
        private double _fullReportMwh;
        private double _fullWmiMwh;
        private int _cycles = -1;
        private DateTime _lastFullQuery = DateTime.MinValue;

        public static string LastError = "";

        public event EventHandler Updated;

        public BatteryService(Settings settings)
        {
            _settings = settings;
            _designMwh = settings.GetDouble("design_mwh", 0);
            _fullReportMwh = settings.GetDouble("full_mwh", 0);
            _cycles = settings.GetInt("cycles", -1);
            _latest = QuickSample();
            _history.Add(ToPoint(_latest));
            _worker = new Thread(WorkerLoop);
            _worker.IsBackground = true;
            _worker.Name = "BatteryWattTray.Sampler";
            _worker.Start();
        }

        public BatteryReading Latest
        {
            get { lock (_gate) { return _latest; } }
        }

        public string DeviceName
        {
            get { return _settings.Get("device", ""); }
        }

        public List<HistoryPoint> GetHistory()
        {
            lock (_gate)
            {
                DateTime cutoff = DateTime.Now.AddMinutes(-HistoryWindowMinutes - 1);
                int drop = 0;
                while (drop < _history.Count && _history[drop].Time < cutoff) drop++;
                if (drop > 0) _history.RemoveRange(0, drop);
                return new List<HistoryPoint>(_history);
            }
        }

        public void Dispose()
        {
            _stop = true;
            try { if (_worker != null && _worker.IsAlive) _worker.Join(1500); } catch { }
        }

        private static HistoryPoint ToPoint(BatteryReading r)
        {
            return new HistoryPoint { Time = r.Timestamp, Watts = r.Watts, Percent = r.Percent, RemainingWh = r.RemainingWh };
        }

        private static BatteryReading QuickSample()
        {
            BatteryReading r = new BatteryReading();
            r.Timestamp = DateTime.Now;
            Native.SYSTEM_POWER_STATUS sps;
            if (Native.GetSystemPowerStatus(out sps))
            {
                r.HasBattery = (sps.BatteryFlag & 128) == 0 && sps.BatteryFlag != 255;
                r.AcOnline = sps.ACLineStatus == 1;
                r.Charging = r.AcOnline && (sps.BatteryFlag & 8) != 0;
                r.Discharging = r.HasBattery && !r.AcOnline;
                r.Percent = sps.BatteryLifePercent == 255 ? 0 : sps.BatteryLifePercent;
                r.TimeRemainingSec = (r.Discharging && sps.BatteryLifeTime > 0) ? sps.BatteryLifeTime : -1;
            }
            return r;
        }

        private void WorkerLoop()
        {
            try { LoadStaticInfo(); } catch { }
            while (!_stop)
            {
                BatteryReading r = null;
                try { r = SampleWmi(); } catch (Exception ex) { LastError = ex.Message; }
                if (r != null)
                {
                    lock (_gate)
                    {
                        TryEstimateWatts(r);
                        _latest = r;
                        _history.Add(ToPoint(r));
                        DateTime cutoff = r.Timestamp.AddMinutes(-HistoryWindowMinutes - 1);
                        while (_history.Count > 0 && _history[0].Time < cutoff) _history.RemoveAt(0);
                    }
                    EventHandler h = Updated;
                    if (h != null) { try { h(this, EventArgs.Empty); } catch { } }
                }
                for (int i = 0; i < RefreshMs / 100 && !_stop; i++) Thread.Sleep(100);
            }
        }

        private void TryEstimateWatts(BatteryReading r)
        {
            if (!r.Discharging || r.Watts > 0 || r.RemainingWh <= 0) return;
            for (int i = 0; i < _history.Count; i++)
            {
                HistoryPoint p = _history[i];
                double seconds = (r.Timestamp - p.Time).TotalSeconds;
                if (seconds < 45) break;
                if (p.RemainingWh <= 0) continue;
                double watts = (p.RemainingWh - r.RemainingWh) / seconds * 3600.0;
                if (watts > 0.05 && watts < 200)
                {
                    r.Watts = watts;
                    r.CurrentA = r.VoltageV > 0.5 ? watts / r.VoltageV : 0;
                    return;
                }
            }
        }

        private static double Prop(ManagementBaseObject mo, string name, double def)
        {
            try
            {
                object v = mo[name];
                if (v == null) return def;
                return Convert.ToDouble(v, CultureInfo.InvariantCulture);
            }
            catch { return def; }
        }

        private BatteryReading SampleWmi()
        {
            BatteryReading r = QuickSample();
            double voltageMv = 0, dischargeMw = 0, chargeMw = 0, rateMw = 0, remainingMwh = 0;
            int voltageCount = 0, instances = 0;
            bool charging = false, powerOnline = false;

            try
            {
                ManagementScope scope = new ManagementScope(@"root\wmi");
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher(scope,
                    new ObjectQuery("SELECT * FROM BatteryStatus")))
                using (ManagementObjectCollection results = searcher.Get())
                {
                    foreach (ManagementBaseObject raw in results)
                    {
                        using (ManagementBaseObject mo = raw)
                        {
                            instances++;
                            double v = Prop(mo, "Voltage", 0);
                            if (v > 0) { voltageMv += v; voltageCount++; }
                            dischargeMw += Math.Max(0, Prop(mo, "DischargeRate", 0));
                            chargeMw += Math.Max(0, Prop(mo, "ChargeRate", 0));
                            rateMw += Prop(mo, "Rate", 0);
                            remainingMwh += Math.Max(0, Prop(mo, "RemainingCapacity", 0));
                            if (Prop(mo, "Charging", 0) > 0) charging = true;
                            if (Prop(mo, "PowerOnline", 0) > 0) powerOnline = true;
                        }
                    }
                }
            }
            catch (Exception ex) { LastError = "BatteryStatus: " + ex.Message; }

            if (DateTime.Now - _lastFullQuery > TimeSpan.FromSeconds(30))
            {
                _lastFullQuery = DateTime.Now;
                try
                {
                    using (ManagementObjectSearcher s2 = new ManagementObjectSearcher(new ManagementScope(@"root\wmi"),
                        new ObjectQuery("SELECT * FROM BatteryFullChargedCapacity")))
                    using (ManagementObjectCollection c2 = s2.Get())
                    {
                        double sum = 0;
                        foreach (ManagementBaseObject raw2 in c2)
                        {
                            using (ManagementBaseObject o2 = raw2)
                            {
                                double v = Prop(o2, "FullChargedCapacity", 0);
                                if (v > 0) sum += v;
                            }
                        }
                        if (sum > 0) _fullWmiMwh = sum;
                    }
                }
                catch { }
            }

            if (instances > 0) r.HasBattery = true;
            r.AcOnline = r.AcOnline || powerOnline;
            r.Charging = charging && r.AcOnline;
            r.Discharging = r.HasBattery && !r.AcOnline;

            if (voltageCount > 0) r.VoltageV = voltageMv / voltageCount / 1000.0;
            if (remainingMwh > 0) r.RemainingWh = remainingMwh / 1000.0;

            double fullMwh = _fullWmiMwh > 0 ? _fullWmiMwh : _fullReportMwh;
            r.FullWh = fullMwh > 0 ? fullMwh / 1000.0 : 0;
            r.DesignWh = _designMwh > 0 ? _designMwh / 1000.0 : 0;
            r.CycleCount = _cycles;

            int pct = -1;
            Native.SYSTEM_POWER_STATUS sps;
            if (Native.GetSystemPowerStatus(out sps) && sps.BatteryLifePercent != 255) pct = sps.BatteryLifePercent;
            if (pct < 0 && r.FullWh > 0 && r.RemainingWh > 0) pct = (int)Math.Round(r.RemainingWh / r.FullWh * 100.0);
            if (pct < 0) pct = 0;
            if (pct > 100) pct = 100;
            r.Percent = pct;

            double wattsMw = 0;
            if (r.Discharging) wattsMw = dischargeMw > 0 ? dischargeMw : Math.Abs(rateMw);
            else if (r.Charging) wattsMw = chargeMw > 0 ? chargeMw : Math.Abs(rateMw);
            r.Watts = wattsMw / 1000.0;
            if (r.Watts > 200) r.Watts = 0;
            r.CurrentA = (r.VoltageV > 0.5 && r.Watts > 0) ? r.Watts / r.VoltageV : 0;

            if (r.Discharging && r.Watts > 0.05 && r.RemainingWh > 0)
            {
                if (Native.GetSystemPowerStatus(out sps) && sps.BatteryLifeTime > 0)
                    r.TimeRemainingSec = sps.BatteryLifeTime;
                else
                    r.TimeRemainingSec = r.RemainingWh / r.Watts * 3600.0;
            }
            else r.TimeRemainingSec = -1;

            if (r.Charging && r.Watts > 0.05 && r.FullWh > r.RemainingWh && r.RemainingWh > 0)
                r.TimeToFullSec = (r.FullWh - r.RemainingWh) / r.Watts * 3600.0;
            else r.TimeToFullSec = -1;

            r.Timestamp = DateTime.Now;
            return r;
        }

        private static double NodeDouble(XmlNode node)
        {
            if (node == null) return 0;
            double v;
            if (double.TryParse(node.InnerText.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out v)) return v;
            return 0;
        }

        private void LoadStaticInfo()
        {
            double design = 0, full = 0;
            int cycles = -1;
            string tmp = Path.Combine(Path.GetTempPath(), "batterywatttray_" + Process.GetCurrentProcess().Id + ".xml");
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo("powercfg.exe", "/batteryreport /xml /output \"" + tmp + "\"");
                psi.UseShellExecute = false;
                psi.CreateNoWindow = true;
                psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true;
                psi.RedirectStandardError = true;
                using (Process p = Process.Start(psi))
                {
                    p.StandardOutput.ReadToEnd();
                    p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(20000)) { try { p.Kill(); } catch { } }
                }
                if (File.Exists(tmp))
                {
                    XmlDocument doc = new XmlDocument();
                    doc.Load(tmp);
                    XmlNamespaceManager ns = new XmlNamespaceManager(doc.NameTable);
                    ns.AddNamespace("b", "http://schemas.microsoft.com/battery/2012");
                    XmlNode batt = doc.SelectSingleNode("//b:Battery", ns);
                    if (batt != null)
                    {
                        design = NodeDouble(batt.SelectSingleNode("b:DesignCapacity", ns));
                        full = NodeDouble(batt.SelectSingleNode("b:FullChargeCapacity", ns));
                        double c = NodeDouble(batt.SelectSingleNode("b:CycleCount", ns));
                        if (c > 0) cycles = (int)c;
                        XmlNode name = batt.SelectSingleNode("b:Id", ns);
                        if (name != null && name.InnerText.Trim().Length > 0)
                            _settings.Set("device", name.InnerText.Trim());
                    }
                }
            }
            catch { }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); } catch { }
            }

            bool dirty = false;
            if (design > 0) { _designMwh = design; _settings.SetDouble("design_mwh", design); dirty = true; }
            if (full > 0) { _fullReportMwh = full; _settings.SetDouble("full_mwh", full); dirty = true; }
            if (cycles >= 0) { _cycles = cycles; _settings.SetInt("cycles", cycles); dirty = true; }
            if (dirty) _settings.Save();
        }
    }
}
