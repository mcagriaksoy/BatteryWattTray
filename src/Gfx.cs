// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace BatteryWattTray
{
    internal static class Gfx
    {
        public const string FontName = "Segoe UI";
        public static readonly StringFormat Typo;

        static Gfx()
        {
            Typo = (StringFormat)StringFormat.GenericTypographic.Clone();
            Typo.FormatFlags |= StringFormatFlags.NoWrap;
        }

        public static Font MakeFont(float pixelSize, FontStyle style)
        {
            if (pixelSize < 1f) pixelSize = 1f;
            return new Font(FontName, pixelSize, style, GraphicsUnit.Pixel);
        }

        public static SizeF Measure(Graphics g, string s, Font f)
        {
            return g.MeasureString(s, f, 10000, Typo);
        }

        public static void Text(Graphics g, string s, Font f, Color c, float x, float y)
        {
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, x, y, Typo);
        }

        public static void TextRight(Graphics g, string s, Font f, Color c, float right, float y)
        {
            SizeF sz = Measure(g, s, f);
            using (SolidBrush b = new SolidBrush(c)) g.DrawString(s, f, b, right - sz.Width, y, Typo);
        }

        public static void TextCenter(Graphics g, string s, Font f, Color c, RectangleF r)
        {
            using (SolidBrush b = new SolidBrush(c))
            using (StringFormat sf = (StringFormat)Typo.Clone())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(s, f, b, r, sf);
            }
        }

        public static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            GraphicsPath p = new GraphicsPath();
            float d = radius * 2f;
            if (d > r.Width) d = r.Width;
            if (d > r.Height) d = r.Height;
            if (d <= 0.6f)
            {
                p.AddRectangle(r);
                return p;
            }
            p.AddArc(r.X, r.Y, d, d, 180f, 90f);
            p.AddArc(r.Right - d, r.Y, d, d, 270f, 90f);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0f, 90f);
            p.AddArc(r.X, r.Bottom - d, d, d, 90f, 90f);
            p.CloseFigure();
            return p;
        }

        public static GraphicsPath BoltPath(float x, float y, float w, float h)
        {
            PointF[] pts = new PointF[]
            {
                new PointF(x + w * 0.58f, y),
                new PointF(x + w * 0.02f, y + h * 0.60f),
                new PointF(x + w * 0.40f, y + h * 0.60f),
                new PointF(x + w * 0.28f, y + h),
                new PointF(x + w * 0.98f, y + h * 0.36f),
                new PointF(x + w * 0.56f, y + h * 0.36f)
            };
            GraphicsPath p = new GraphicsPath();
            p.AddPolygon(pts);
            p.CloseFigure();
            return p;
        }

        /// <summary>Draws an iPhone style battery: rounded body, proportional fill, % text inside.
        /// interior: -1 = original tinted look (popup), 0 = transparent, 1 = translucent glass, 2 = opaque panel.</summary>
        public static void DrawBattery(Graphics g, RectangleF bounds, double percent, bool charging, int interior = -1)
        {
            float h = bounds.Height;
            float w = bounds.Width;
            if (w < 12f || h < 8f) return;

            float nubW = Math.Max(2.0f, h * 0.11f);
            float gap = Math.Max(1.2f, h * 0.045f);
            float capW = nubW;
            RectangleF body = new RectangleF(bounds.X, bounds.Y, w - capW - gap, h);
            float radius = h * 0.29f;
            float stroke = Math.Max(1.4f, h * 0.058f);
            float inset = stroke + Math.Max(1.2f, h * 0.05f);
            float innerW = Math.Max(1f, body.Width - inset * 2f);
            float innerH = Math.Max(1f, body.Height - inset * 2f);

            Color accent = Theme.ColorFor(percent, charging);
            Color light = Theme.Lighten(accent, 0.20f);
            Color dark = Theme.Darken(accent, 0.10f);

            double frac = percent / 100.0;
            if (frac < 0.0) frac = 0.0;
            if (frac > 1.0) frac = 1.0;

            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            using (GraphicsPath bp = RoundRect(body, radius))
            {
                if (interior < 0)
                {
                    using (SolidBrush tint = new SolidBrush(Theme.WithAlpha(accent, 24)))
                        g.FillPath(tint, bp);
                }
                else if (interior == 1)
                {
                    using (SolidBrush back = new SolidBrush(Color.FromArgb(104, 255, 255, 255)))
                        g.FillPath(back, bp);
                }
                else if (interior >= 2)
                {
                    using (SolidBrush back = new SolidBrush(Color.FromArgb(255, 74, 74, 86)))
                        g.FillPath(back, bp);
                }

                float fillW = (float)(innerW * frac);
                if (fillW > 0.4f)
                {
                    float minW = Math.Min(innerH * 0.95f, innerW);
                    if (fillW < minW) fillW = minW;
                    if (fillW > innerW) fillW = innerW;
                    RectangleF fill = new RectangleF(body.X + inset, body.Y + inset, fillW, innerH);

                    GraphicsState st2 = g.Save();
                    g.SetClip(bp, CombineMode.Intersect);
                    using (GraphicsPath fp = RoundRect(fill, Math.Max(1f, innerH * 0.26f)))
                    using (LinearGradientBrush lgb = new LinearGradientBrush(
                        new RectangleF(fill.X - 1f, fill.Y - 1f, fill.Width + 2f, fill.Height + 2f),
                        light, dark, LinearGradientMode.Vertical))
                    {
                        g.FillPath(lgb, fp);
                    }
                    g.Restore(st2);
                }

                using (Pen pen = new Pen(accent, stroke))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, bp);
                }
            }

            // terminal nub (always outside, small)
            using (SolidBrush sb = new SolidBrush(accent))
            {
                float nh = h * 0.42f;
                RectangleF nr = new RectangleF(body.Right + gap, bounds.Y + (h - nh) / 2f, capW, nh);
                using (GraphicsPath np = RoundRect(nr, capW * 0.45f))
                    g.FillPath(sb, np);
            }

            // charging bolt sits inside the battery body, right-aligned
            float boltW = 0f, boltH = 0f, boltX = 0f, boltY = 0f;
            if (charging)
            {
                boltH = Math.Max(4f, innerH * 1.04f);
                boltW = boltH * 0.60f;
                boltX = body.Right - inset - boltW;
                boltY = body.Y + inset + (innerH - boltH) / 2f;
            }

            float fillRight = body.X + inset + (float)(innerW * frac);
            if (frac > 0.02) fillRight = Math.Max(fillRight, body.X + inset + Math.Min(innerW, innerH * 0.95f));

            if (charging)
            {
                bool boltOnFill = fillRight >= boltX + boltW * 0.5f;
                using (GraphicsPath bolt = BoltPath(boltX, boltY, boltW, boltH))
                {
                    if (boltOnFill)
                    {
                        using (SolidBrush db = new SolidBrush(Theme.TextOnFill))
                            g.FillPath(db, bolt);
                    }
                    else
                    {
                        using (Pen op = new Pen(Color.FromArgb(150, 0, 0, 0), Math.Max(0.7f, boltW * 0.12f)))
                        {
                            op.LineJoin = LineJoin.Round;
                            g.DrawPath(op, bolt);
                        }
                        using (SolidBrush wb = new SolidBrush(Color.White))
                            g.FillPath(wb, bolt);
                    }
                }
            }

            // percentage text (when charging, centered in the space left of the bolt)
            string text = ((int)Math.Round(percent)).ToString() + "%";
            float em = h * 0.52f;
            float textLeft = body.X;
            float textRight = charging ? boltX - Math.Max(0.6f, h * 0.025f) : body.Right;
            float textW = Math.Max(6f, textRight - textLeft);
            Font f = MakeFont(em, FontStyle.Bold);
            SizeF sz = Measure(g, text, f);
            float maxW = textW * 0.92f;
            if (sz.Width > maxW && sz.Width > 0f)
            {
                em = Math.Max(3f, em * (maxW / sz.Width));
                f.Dispose();
                f = MakeFont(em, FontStyle.Bold);
                sz = Measure(g, text, f);
            }

            float cx = textLeft + textW / 2f;
            bool onFill = fillRight >= cx + sz.Width / 2f + 1.5f;
            Color textColor = onFill ? Theme.TextOnFill : Color.White;

            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
            using (StringFormat sf = (StringFormat)Typo.Clone())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                RectangleF tr = new RectangleF(textLeft, body.Y + em * 0.04f, textW, body.Height);
                if (!onFill)
                {
                    // soft dark halo: keeps the number readable when the fill edge runs through it
                    float o = Math.Max(0.8f, em * 0.055f);
                    using (SolidBrush ob = new SolidBrush(Color.FromArgb(110, 0, 0, 0)))
                    {
                        g.DrawString(text, f, ob, new RectangleF(tr.X - o, tr.Y, tr.Width, tr.Height), sf);
                        g.DrawString(text, f, ob, new RectangleF(tr.X + o, tr.Y, tr.Width, tr.Height), sf);
                        g.DrawString(text, f, ob, new RectangleF(tr.X, tr.Y - o, tr.Width, tr.Height), sf);
                        g.DrawString(text, f, ob, new RectangleF(tr.X, tr.Y + o, tr.Width, tr.Height), sf);
                    }
                }
                using (SolidBrush tb = new SolidBrush(textColor))
                    g.DrawString(text, f, tb, tr, sf);
            }
            f.Dispose();
            g.Restore(state);
        }

        /// <summary>Tiny battery glyph for the notification area. Number only, no % sign, to stay legible at 16px.</summary>
        public static void DrawTrayGlyph(Graphics g, float size, double percent, bool charging)
        {
            float S = size;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;

            float stroke = Math.Max(1f, S * 0.075f);
            float top = S * 0.16f;
            float h = S * 0.68f;
            float nubW = Math.Max(1.2f, S * 0.095f);
            float gap = Math.Max(0.7f, S * 0.04f);
            float capW = charging ? nubW * 1.9f : nubW;
            RectangleF body = new RectangleF(stroke * 0.5f, top, S - capW - gap - stroke * 0.5f, h);
            float radius = h * 0.27f;
            float inset = stroke + Math.Max(0.5f, S * 0.028f);
            float innerW = Math.Max(0.8f, body.Width - inset * 2f);
            float innerH = Math.Max(0.8f, body.Height - inset * 2f);

            bool noBattery = percent < 0;
            if (noBattery) percent = 0;
            Color accent = noBattery ? Theme.DimText : Theme.ColorFor(percent, charging);
            double frac = percent / 100.0;
            if (frac < 0.0) frac = 0.0;
            if (frac > 1.0) frac = 1.0;

            using (GraphicsPath bp = RoundRect(body, radius))
            {
                using (SolidBrush dim = new SolidBrush(Theme.WithAlpha(accent, 56)))
                    g.FillPath(dim, bp);

                GraphicsState st = g.Save();
                g.SetClip(bp, CombineMode.Intersect);
                float fw = (float)(innerW * frac);
                if (!noBattery && fw > 0.25f)
                {
                    float minW = Math.Min(innerH * 0.9f, innerW);
                    if (fw < minW) fw = minW;
                    if (fw > innerW) fw = innerW;
                    using (GraphicsPath fp = RoundRect(new RectangleF(body.X + inset, body.Y + inset, fw, innerH), Math.Max(0.8f, innerH * 0.3f)))
                    using (SolidBrush fb = new SolidBrush(accent))
                        g.FillPath(fb, fp);
                }
                // keep white text readable on top of bright fills
                using (SolidBrush ov = new SolidBrush(Color.FromArgb(70, 0, 0, 0)))
                    g.FillPath(ov, bp);
                g.Restore(st);

                using (Pen pen = new Pen(accent, stroke))
                {
                    pen.LineJoin = LineJoin.Round;
                    g.DrawPath(pen, bp);
                }
            }

            using (SolidBrush sb = new SolidBrush(accent))
            {
                if (charging)
                {
                    float bh = h * 0.66f;
                    using (GraphicsPath bolt = BoltPath(body.Right + gap * 0.7f, top + (h - bh) / 2f, capW * 1.02f, bh))
                        g.FillPath(sb, bolt);
                }
                else
                {
                    float nh = h * 0.40f;
                    RectangleF nr = new RectangleF(body.Right + gap, top + (h - nh) / 2f, capW, nh);
                    using (GraphicsPath np = RoundRect(nr, capW * 0.45f))
                        g.FillPath(sb, np);
                }
            }

            string text = noBattery ? "–" : ((int)Math.Round(percent)).ToString();
            float em = h * 0.70f;
            Font f = MakeFont(em, FontStyle.Bold);
            SizeF sz = Measure(g, text, f);
            float maxW = body.Width - stroke * 1.4f;
            if (sz.Width > maxW && sz.Width > 0f)
            {
                em = Math.Max(2.5f, em * (maxW / sz.Width));
                f.Dispose();
                f = MakeFont(em, FontStyle.Bold);
            }
            using (SolidBrush tb = new SolidBrush(Color.White))
            using (StringFormat sf = (StringFormat)Typo.Clone())
            {
                sf.Alignment = StringAlignment.Center;
                sf.LineAlignment = StringAlignment.Center;
                g.DrawString(text, f, tb, new RectangleF(body.X, body.Y + em * 0.03f, body.Width, body.Height), sf);
            }
            f.Dispose();
        }

        public static Bitmap RenderTrayBitmap(int size, double percent, bool charging)
        {
            Bitmap bmp = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.CompositingQuality = CompositingQuality.HighQuality;
                DrawTrayGlyph(g, size, percent, charging);
            }
            return bmp;
        }
    }
}
