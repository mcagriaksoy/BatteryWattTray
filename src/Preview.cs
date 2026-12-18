// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace BatteryWattTray
{
    /// <summary>Renders sample images of every surface (--preview &lt;dir&gt;) for visual checks without running the app.</summary>
    internal static class Preview
    {
        public static void Run(string outDir)
        {
            Directory.CreateDirectory(outDir);

            PopupModel discharge = MakePopup(false);
            PopupModel charge = MakePopup(true);

            SaveBitmap(Path.Combine(outDir, "popup_discharge.png"), RenderPopup(discharge, 1f));
            SaveBitmap(Path.Combine(outDir, "popup_discharge_125.png"), RenderPopup(discharge, 1.25f));
            SaveBitmap(Path.Combine(outDir, "popup_charge.png"), RenderPopup(charge, 1f));

            SaveBitmap(Path.Combine(outDir, "widget_small.png"), RenderWidget(74, false, false, 1f, 0));
            SaveBitmap(Path.Combine(outDir, "widget_small_2x.png"), RenderWidget(74, false, false, 2f, 1));
            SaveBitmap(Path.Combine(outDir, "widget_small_charge.png"), RenderWidget(42, true, false, 1f, 1));
            SaveBitmap(Path.Combine(outDir, "widget_small_charge_2x.png"), RenderWidget(42, true, false, 2f, 0));
            SaveBitmap(Path.Combine(outDir, "widget_small_full_charge.png"), RenderWidget(100, true, false, 2f, 0));
            SaveBitmap(Path.Combine(outDir, "widget_medium.png"), RenderWidget(74, false, false, 2f, 2));
            SaveBitmap(Path.Combine(outDir, "widget_large_charge.png"), RenderWidget(42, true, false, 2f, 3));
            SaveBitmap(Path.Combine(outDir, "widget_back0.png"), RenderWidget(42, true, false, 2f, 1, 0));
            SaveBitmap(Path.Combine(outDir, "widget_back1.png"), RenderWidget(42, true, false, 2f, 1, 1));
            SaveBitmap(Path.Combine(outDir, "widget_back2.png"), RenderWidget(42, true, false, 2f, 1, 2));

            int[] sizes = new int[] { 16, 20, 24, 32 };
            SaveBitmap(Path.Combine(outDir, "tray_85.png"), RenderTraySheet(sizes, 85, false));
            SaveBitmap(Path.Combine(outDir, "tray_7.png"), RenderTraySheet(sizes, 7, false));
            SaveBitmap(Path.Combine(outDir, "tray_100_chg.png"), RenderTraySheet(sizes, 100, true));
            SaveBitmap(Path.Combine(outDir, "tray_42_chg.png"), RenderTraySheet(sizes, 42, true));
        }

        private static PopupModel MakePopup(bool charging)
        {
            PopupModel m = new PopupModel();
            m.Title = "AP18E7M";
            m.History = MakeHistory(charging);
            BatteryReading r = new BatteryReading();
            r.HasBattery = true;
            r.Timestamp = DateTime.Now;
            r.FullWh = 50.635;
            r.DesignWh = 58.751;
            r.CycleCount = 236;
            r.VoltageV = charging ? 15.42 : 14.35;
            if (charging)
            {
                r.Percent = 42;
                r.Charging = true;
                r.AcOnline = true;
                r.Watts = 31.6;
                r.CurrentA = r.Watts / r.VoltageV;
                r.RemainingWh = 21.27;
                r.TimeToFullSec = (r.FullWh - r.RemainingWh) / r.Watts * 3600.0;
            }
            else
            {
                r.Percent = 73;
                r.Discharging = true;
                r.Watts = 12.4;
                r.CurrentA = r.Watts / r.VoltageV;
                r.RemainingWh = 36.96;
                r.TimeRemainingSec = 178 * 60;
            }
            m.Reading = r;
            return m;
        }

        private static List<HistoryPoint> MakeHistory(bool charging)
        {
            List<HistoryPoint> list = new List<HistoryPoint>();
            DateTime now = DateTime.Now;
            Random rnd = new Random(charging ? 7 : 3);
            int n = 15 * 60 / 2;
            for (int i = 0; i < n; i++)
            {
                double t = i * 2.0;
                double baseW = charging ? 31.0 : 12.4;
                double w = baseW
                    + (charging ? 1.4 * Math.Sin(t / 55.0) : 3.6 * Math.Sin(t / 80.0 + 0.6) + 1.5 * Math.Sin(t / 23.0))
                    + (rnd.NextDouble() - 0.5) * (charging ? 1.2 : 1.6);
                if (w < 1.0) w = 1.0;
                double pct = charging ? 34.0 + t / 900.0 * 8.0 : 75.5 - t / 900.0 * 2.5;
                list.Add(new HistoryPoint { Time = now.AddSeconds(-(n - 1 - i) * 2.0), Watts = Math.Round(w, 2), Percent = Math.Round(pct, 1) });
            }
            return list;
        }

        private static Bitmap RenderPopup(PopupModel m, float scale)
        {
            int w = (int)Math.Ceiling(PopupRenderer.W * scale);
            int h = (int)Math.Ceiling(PopupRenderer.Height * scale);
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(70, 70, 78));
                g.ScaleTransform(scale, scale);
                PopupRenderer.Draw(g, new RectangleF(0, 0, PopupRenderer.W, PopupRenderer.Height), m);
            }
            return bmp;
        }

        private static Bitmap RenderWidget(double percent, bool charging, bool hover, float scale, int sizeIndex, int interior = 0)
        {
            float lw = WidgetRenderer.Sizes[sizeIndex][0];
            float lh = WidgetRenderer.Sizes[sizeIndex][1];
            int w = (int)Math.Ceiling(lw * scale) + 2;
            int h = (int)Math.Ceiling(lh * scale) + 2;
            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(90, 110, 140));
                g.TranslateTransform(1f, 1f);
                g.ScaleTransform(scale, scale);
                WidgetRenderer.Draw(g, new RectangleF(0, 0, lw, lh), percent, charging, hover, interior);
            }
            return bmp;
        }

        private static Bitmap RenderTraySheet(int[] sizes, double percent, bool charging)
        {
            const int zoom = 6;
            const int pad = 10;
            int maxSize = 0;
            for (int i = 0; i < sizes.Length; i++) if (sizes[i] > maxSize) maxSize = sizes[i];
            int tile = maxSize * zoom;
            int sheetW = sizes.Length * (tile + pad) + pad;
            int sheetH = 2 * (tile + pad) + pad;
            Bitmap sheet = new Bitmap(sheetW, sheetH, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(sheet))
            {
                g.Clear(Color.FromArgb(120, 120, 128));
                g.InterpolationMode = InterpolationMode.NearestNeighbor;
                g.PixelOffsetMode = PixelOffsetMode.Half;
                Color[] backs = new Color[] { Color.FromArgb(31, 31, 31), Color.FromArgb(243, 243, 243) };
                for (int row = 0; row < 2; row++)
                {
                    for (int i = 0; i < sizes.Length; i++)
                    {
                        int s = sizes[i];
                        int x = pad + i * (tile + pad);
                        int y = pad + row * (tile + pad);
                        using (SolidBrush b = new SolidBrush(backs[row])) g.FillRectangle(b, x, y, tile, tile);
                        int off = (tile - s * zoom) / 2;
                        using (Bitmap icon = Gfx.RenderTrayBitmap(s, percent, charging))
                        using (Bitmap big = new Bitmap(s * zoom, s * zoom, PixelFormat.Format32bppArgb))
                        {
                            using (Graphics gb = Graphics.FromImage(big))
                            {
                                gb.InterpolationMode = InterpolationMode.NearestNeighbor;
                                gb.PixelOffsetMode = PixelOffsetMode.Half;
                                gb.DrawImage(icon, new Rectangle(0, 0, s * zoom, s * zoom), 0, 0, s, s, GraphicsUnit.Pixel);
                            }
                            g.DrawImage(big, x + off, y + off);
                        }
                    }
                }
            }
            return sheet;
        }

        private static void SaveBitmap(string path, Bitmap bmp)
        {
            using (bmp) bmp.Save(path, ImageFormat.Png);
        }
    }
}
