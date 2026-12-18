// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Globalization;

namespace BatteryWattTray
{
    public sealed class PopupModel
    {
        public BatteryReading Reading;
        public List<HistoryPoint> History = new List<HistoryPoint>();
        public string Title = Loc.P("Battery", "Batarya");
        public bool Pinned;
    }

    internal static class Fmt
    {
        public static string Watts(double w)
        {
            return w > 0 ? string.Format(CultureInfo.CurrentCulture, "{0:0.0} W", w) : "—";
        }
        public static string WattsBare(double w)
        {
            return string.Format(CultureInfo.CurrentCulture, "{0:0.0}", w);
        }
        public static string Volts(double v)
        {
            return v > 0 ? string.Format(CultureInfo.CurrentCulture, "{0:0.00} V", v) : "—";
        }
        public static string Amps(double a)
        {
            return a > 0 ? string.Format(CultureInfo.CurrentCulture, "{0:0.00} A", a) : "—";
        }
        public static string Wh(double wh)
        {
            return string.Format(CultureInfo.CurrentCulture, "{0:0.0} Wh", wh);
        }
        public static string Dur(double sec)
        {
            if (sec <= 0 || sec > 7 * 24 * 3600) return "—";
            int min = (int)Math.Round(sec / 60.0);
            if (min < 1) return Loc.P("< 1 min", "< 1 dk");
            if (min < 60) return string.Format(CultureInfo.CurrentCulture, Loc.P("{0} min", "{0} dk"), min);
            int h = min / 60;
            int m = min % 60;
            if (m == 0) return string.Format(CultureInfo.CurrentCulture, Loc.P("{0} h", "{0} sa"), h);
            return string.Format(CultureInfo.CurrentCulture, Loc.P("{0} h {1} min", "{0} sa {1} dk"), h, m);
        }
    }

    /// <summary>GNOME / Adwaita-dark inspired details popup: flat surfaces, large rounded corners, tonal tiles, pill status badge.</summary>
    internal static class PopupRenderer
    {
        public const float W = 350f;
        public const float PadX = 20f;
        public const float PadTop = 18f;
        public const float PadBottom = 16f;
        public const float Radius = 20f;

        private const float HeaderH = 22f;
        private const float MainH = 62f;
        private const float CardH = 48f;
        private const float CardGap = 8f;
        private const float CardRadius = 14f;
        private const float GraphTitleH = 18f;
        private const float GraphGap = 6f;
        private const float GraphH = 56f;
        private const float FooterH = 14f;

        // Adwaita dark palette
        public static readonly Color Panel = Color.FromArgb(36, 36, 36);
        private static readonly Color PanelStroke = Color.FromArgb(30, 255, 255, 255);
        private static readonly Color Tile = Color.FromArgb(52, 52, 54);
        private static readonly Color TileStroke = Color.FromArgb(16, 255, 255, 255);
        private static readonly Color ChartBg = Color.FromArgb(44, 44, 46);
        private static readonly Color Txt = Color.FromArgb(255, 255, 255);
        private static readonly Color Sub = Color.FromArgb(206, 206, 213);
        private static readonly Color Dim = Color.FromArgb(174, 174, 182);
        private static readonly Color Separator = Color.FromArgb(24, 255, 255, 255);

        private static float GridH { get { return CardH * 3f + CardGap * 2f; } }
        private static float GraphBlockH { get { return GraphTitleH + GraphGap + GraphH; } }

        public static float Height
        {
            get
            {
                return PadTop + HeaderH + 10f + MainH + 14f + GridH + 14f + 1f + 12f + GraphBlockH + 10f + FooterH + PadBottom;
            }
        }

        public static string StatusText(BatteryReading r, out Color accent)
        {
            if (r == null || !r.HasBattery) { accent = Dim; return Loc.P("No battery", "Pil yok"); }
            if (r.Charging) { accent = Theme.Charge; return r.Percent >= 100 ? Loc.P("Fully charged", "Tam dolu") : Loc.P("Charging", "Şarj oluyor"); }
            if (r.AcOnline && r.Percent >= 99) { accent = Theme.Charge; return Loc.P("Fully charged", "Tam dolu"); }
            if (r.AcOnline) { accent = Sub; return Loc.P("Plugged in", "Prize takılı"); }
            accent = Theme.ColorFor(r.Percent, false);
            if (r.Percent <= 20) return Loc.P("Battery low", "Pil azalıyor");
            return Loc.P("On battery", "Pilde");
        }

        public static void Draw(Graphics g, RectangleF b, PopupModel m)
        {
            BatteryReading r = m != null ? m.Reading : null;
            if (r == null) r = new BatteryReading();

            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            // ClearType (sub-pixel) for crisp small text: the popup is an opaque window,
            // unlike the per-pixel-alpha layered widget where grey AA is required.
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            // ---------- panel ----------
            using (GraphicsPath bgp = Gfx.RoundRect(b, Radius))
            {
                using (SolidBrush sb = new SolidBrush(Panel)) g.FillPath(sb, bgp);
                using (Pen pen = new Pen(PanelStroke, 1f)) g.DrawPath(pen, bgp);
            }

            float x0 = b.X + PadX;
            float x1 = b.Right - PadX;
            float contentW = x1 - x0;
            float y = b.Y + PadTop;

            // ---------- header: title + status pill ----------
            using (Font fTitle = Gfx.MakeFont(12.5f, FontStyle.Bold))
            using (Font fPill = Gfx.MakeFont(10.5f, FontStyle.Bold))
            {
                Color pillColor;
                string status = StatusText(r, out pillColor);
                SizeF ps = Gfx.Measure(g, status, fPill);
                float pillW = Math.Max(HeaderH, ps.Width + 20f);
                float pillH = HeaderH;
                RectangleF pill = new RectangleF(x1 - pillW, y, pillW, pillH);
                using (GraphicsPath pp = Gfx.RoundRect(pill, pillH / 2f))
                using (SolidBrush pb = new SolidBrush(Theme.WithAlpha(pillColor, 46)))
                    g.FillPath(pb, pp);
                Gfx.TextCenter(g, status, fPill, Theme.Lighten(pillColor, 0.14f), pill);
                Gfx.Text(g, m != null ? m.Title : Loc.P("Battery", "Batarya"), fTitle, Txt, x0, y + 2.5f);
            }
            y += HeaderH + 10f;

            // ---------- main row: big battery + big watts ----------
            RectangleF bat = new RectangleF(x0, y + 2f, 140f, 58f);
            Gfx.DrawBattery(g, bat, r.Percent, r.Charging);
            // DrawBattery uses grey AA internally for the layered widget; restore ClearType for the popup text.
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;

            float rx = bat.Right + 16f;
            using (Font fBig = Gfx.MakeFont(32f, FontStyle.Bold))
            using (Font fCap = Gfx.MakeFont(10.5f, FontStyle.Regular))
            {
                string big = r.Watts > 0 ? Fmt.Watts(r.Watts) : "—";
                Gfx.Text(g, big, fBig, r.Watts > 0 ? Txt : Dim, rx - 2f, y - 3f);
                string cap;
                if (r.Watts > 0)
                {
                    if (r.Charging) cap = Loc.P("Live power · charging", "Anlık güç · şarj");
                    else if (r.Discharging) cap = Loc.P("Live power · discharging", "Anlık güç · deşarj");
                    else cap = Loc.P("Live power", "Anlık güç");
                }
                else cap = Loc.P("Live power unavailable", "Anlık güç okunamıyor");
                Gfx.Text(g, cap, fCap, Sub, rx, y + 41f);
            }
            y += MainH + 14f;

            // ---------- stats grid (tonal GNOME quick-settings style tiles) ----------
            float colGap = 8f;
            float cardW = (contentW - colGap) / 2f;
            string[,] cells = new string[3, 4];
            cells[0, 0] = Loc.P("Time left", "Kalan süre"); cells[0, 1] = Fmt.Dur(r.TimeRemainingSec);
            cells[0, 2] = Loc.P("To full", "Tam dolmaya"); cells[0, 3] = Fmt.Dur(r.TimeToFullSec);
            cells[1, 0] = Loc.P("Voltage", "Voltaj"); cells[1, 1] = Fmt.Volts(r.VoltageV);
            cells[1, 2] = Loc.P("Current", "Akım"); cells[1, 3] = Fmt.Amps(r.CurrentA);
            cells[2, 0] = Loc.P("Energy left", "Kalan enerji");
            cells[2, 1] = (r.RemainingWh > 0 && r.FullWh > 0) ? Fmt.Wh(r.RemainingWh) + " / " + Fmt.Wh(r.FullWh) : "—";
            cells[2, 2] = Loc.P("Battery health", "Batarya sağlığı");
            if (r.DesignWh > 0 && r.FullWh > 0)
            {
                double health = Math.Min(999.0, r.FullWh / r.DesignWh * 100.0);
                string hv = string.Format(CultureInfo.CurrentCulture, "%{0:0}", health);
                if (r.CycleCount >= 0) hv += " · " + string.Format(CultureInfo.CurrentCulture, Loc.P("{0} cycles", "{0} döngü"), r.CycleCount);
                cells[2, 3] = hv;
            }
            else cells[2, 3] = "—";

            using (Font fLabel = Gfx.MakeFont(11f, FontStyle.Regular))
            using (Font fValue = Gfx.MakeFont(14.5f, FontStyle.Bold))
            {
                for (int i = 0; i < 6; i++)
                {
                    int row = i / 2;
                    int col = i % 2;
                    RectangleF card = new RectangleF(x0 + col * (cardW + colGap), y + row * (CardH + CardGap), cardW, CardH);
                    using (GraphicsPath cp = Gfx.RoundRect(card, CardRadius))
                    {
                        using (SolidBrush cb = new SolidBrush(Tile))
                            g.FillPath(cb, cp);
                        using (Pen cpen = new Pen(TileStroke, 1f))
                            g.DrawPath(cpen, cp);
                    }
                    Gfx.Text(g, cells[row, col * 2], fLabel, Sub, card.X + 12f, card.Y + 7f);
                    string val = cells[row, col * 2 + 1];
                    bool dim = val == "—";
                    Gfx.Text(g, val, fValue, dim ? Dim : Txt, card.X + 12f, card.Y + 22.5f);
                }
            }
            y += GridH + 14f;

            // ---------- separator ----------
            using (Pen dp = new Pen(Separator, 1f))
                g.DrawLine(dp, x0, y + 0.5f, x1, y + 0.5f);
            y += 1f + 12f;

            // ---------- history graph ----------
            DrawGraph(g, new RectangleF(x0, y, contentW, GraphBlockH), m != null ? m.History : null);
            y += GraphBlockH + 10f;

            // ---------- footer hint ----------
            using (Font fHint = Gfx.MakeFont(10f, FontStyle.Regular))
            {
                string hint = (m != null && m.Pinned)
                    ? Loc.P("Pinned · double-click to close", "Sabitlendi · kapatmak için çift tıkla")
                    : Loc.P("Double-click to pin", "Sabitlemek için çift tıkla");
                Gfx.TextCenter(g, hint, fHint, Dim, new RectangleF(x0, y, contentW, FooterH));
            }

            g.Restore(state);
        }

        private static void DrawGraph(Graphics g, RectangleF block, List<HistoryPoint> all)
        {
            using (Font fTitle = Gfx.MakeFont(10.5f, FontStyle.Bold))
            using (Font fSmall = Gfx.MakeFont(10.5f, FontStyle.Regular))
            {
                DateTime now = DateTime.Now;
                DateTime winStart = now.AddMinutes(-BatteryService.HistoryWindowMinutes);
                List<HistoryPoint> pts = new List<HistoryPoint>();
                if (all != null)
                {
                    for (int i = 0; i < all.Count; i++)
                        if (all[i].Time >= winStart && all[i].Time <= now.AddSeconds(2)) pts.Add(all[i]);
                }

                double maxW = 0;
                for (int i = 0; i < pts.Count; i++) if (pts[i].Watts > maxW) maxW = pts[i].Watts;
                bool usePercent = pts.Count >= 2 && maxW < 0.3;

                string title = usePercent ? Loc.P("Last 15 min battery (%)", "Son 15 dk pil (%)") : Loc.P("Last 15 min power (W)", "Son 15 dk güç (W)");
                Gfx.Text(g, title, fTitle, Txt, block.X, block.Y);

                if (pts.Count >= 2)
                {
                    double sum = 0, lo = double.MaxValue, hi = double.MinValue;
                    for (int i = 0; i < pts.Count; i++)
                    {
                        double v = usePercent ? pts[i].Percent : pts[i].Watts;
                        sum += v;
                        if (v < lo) lo = v;
                        if (v > hi) hi = v;
                    }
                    double avg = sum / pts.Count;
                    string stats = usePercent
                        ? string.Format(CultureInfo.CurrentCulture, Loc.P("avg %{0:0} · low %{1:0}", "ort %{0:0} · düşük %{1:0}"), avg, lo)
                        : string.Format(CultureInfo.CurrentCulture, Loc.P("avg {0:0.0} W · peak {1:0.0} W", "ort {0:0.0} W · tepe {1:0.0} W"), avg, hi);
                    Gfx.TextRight(g, stats, fSmall, Dim, block.Right, block.Y + 1.5f);
                }

                RectangleF chart = new RectangleF(block.X, block.Y + GraphTitleH + GraphGap, block.Width, GraphH);
                using (GraphicsPath cp = Gfx.RoundRect(chart, CardRadius))
                using (SolidBrush cb = new SolidBrush(ChartBg))
                    g.FillPath(cb, cp);

                if (pts.Count < 2)
                {
                    using (Font fWait = Gfx.MakeFont(10f, FontStyle.Regular))
                        Gfx.TextCenter(g, Loc.P("Collecting data…", "Veri toplanıyor…"), fWait, Dim, chart);
                    return;
                }

                // time window: grow from 45s up to 15 minutes, then scroll
                double span = (now - pts[0].Time).TotalSeconds;
                double window = Math.Max(45.0, Math.Min(span + 2.0, BatteryService.HistoryWindowMinutes * 60.0));
                DateTime t0 = now.AddSeconds(-window);
                double tEnd = (now - t0).TotalSeconds;

                double vMin, vMax;
                if (usePercent)
                {
                    vMin = 0; vMax = 100;
                    double pLo = double.MaxValue, pHi = double.MinValue;
                    for (int i = 0; i < pts.Count; i++) { double v = pts[i].Percent; if (v < pLo) pLo = v; if (v > pHi) pHi = v; }
                    vMin = Math.Max(0, pLo - Math.Max(2, (pHi - pLo) * 0.25));
                    vMax = Math.Min(100, pHi + Math.Max(2, (pHi - pLo) * 0.25));
                    if (vMax - vMin < 4) { vMin = Math.Max(0, vMin - 2); vMax = Math.Min(100, vMax + 2); }
                }
                else
                {
                    double wLo = double.MaxValue, wHi = double.MinValue;
                    for (int i = 0; i < pts.Count; i++) { double v = pts[i].Watts; if (v < wLo) wLo = v; if (v > wHi) wHi = v; }
                    double padV = Math.Max(0.4, (wHi - wLo) * 0.18);
                    vMin = Math.Max(0, wLo - padV);
                    vMax = wHi + padV;
                    if (vMax - vMin < 0.8) vMax = vMin + 0.8;
                }

                float padX = 10f, padTop = 8f, padBottom = 8f;
                float px0 = chart.X + padX, px1 = chart.Right - padX;
                float py0 = chart.Y + padTop, py1 = chart.Bottom - padBottom;

                List<PointF> line = new List<PointF>();
                for (int i = 0; i < pts.Count; i++)
                {
                    double ts = (pts[i].Time - t0).TotalSeconds;
                    if (ts < 0) continue;
                    double v = usePercent ? pts[i].Percent : pts[i].Watts;
                    float px = px0 + (float)(Math.Min(ts, tEnd) / tEnd) * (px1 - px0);
                    float py = py1 - (float)((v - vMin) / (vMax - vMin)) * (py1 - py0);
                    line.Add(new PointF(px, py));
                }
                if (line.Count < 2) return;

                Color lineColor = usePercent ? Theme.ColorFor(pts[pts.Count - 1].Percent, false) : Theme.Graph;
                lineColor = Theme.Lighten(lineColor, 0.10f);

                GraphicsState st = g.Save();
                g.SetClip(chart, CombineMode.Intersect);

                // soft area fill under the line
                using (GraphicsPath area = new GraphicsPath())
                {
                    area.AddLines(line.ToArray());
                    area.AddLine(line[line.Count - 1], new PointF(line[line.Count - 1].X, chart.Bottom));
                    area.AddLine(new PointF(line[line.Count - 1].X, chart.Bottom), new PointF(line[0].X, chart.Bottom));
                    area.CloseFigure();
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new RectangleF(chart.X, chart.Y, chart.Width, chart.Height + 1f),
                        Theme.WithAlpha(lineColor, 84), Theme.WithAlpha(lineColor, 0), LinearGradientMode.Vertical))
                    {
                        g.FillPath(lgb, area);
                    }
                }

                using (Pen pen = new Pen(lineColor, 2f))
                {
                    pen.LineJoin = LineJoin.Round;
                    pen.StartCap = LineCap.Round;
                    pen.EndCap = LineCap.Round;
                    g.DrawLines(pen, line.ToArray());
                }
                g.Restore(st);

                // end dot
                PointF last = line[line.Count - 1];
                using (SolidBrush db = new SolidBrush(ChartBg))
                    g.FillEllipse(db, last.X - 4f, last.Y - 4f, 8f, 8f);
                using (SolidBrush db = new SolidBrush(lineColor))
                    g.FillEllipse(db, last.X - 2.6f, last.Y - 2.6f, 5.2f, 5.2f);
            }
        }
    }
}
