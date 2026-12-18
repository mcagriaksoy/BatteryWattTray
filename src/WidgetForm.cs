// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace BatteryWattTray
{
    public sealed class WidgetForm : Form
    {
        public float DpiScale = 1f;
        public event EventHandler DragStarted;
        public event EventHandler Clicked;
        public event EventHandler Moved;

        private float _logicalW = 58f;
        private float _logicalH = 24f;
        private double _percent = 50;
        private bool _charging;
        private bool _hover;
        private bool _pressed;
        private bool _moved;
        private bool _suppressed;
        private int _interior;
        private Point _pressCursor;
        private Point _pressLoc;

        public WidgetForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = Color.Black;
            Text = "BatteryWattTray";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                cp.ExStyle |= Native.WS_EX_LAYERED; // per-pixel alpha (transparent background)
                return cp;
            }
        }

        public void SetLogicalSize(float w, float h)
        {
            if (Math.Abs(w - _logicalW) < 0.01f && Math.Abs(h - _logicalH) < 0.01f) return;
            _logicalW = w;
            _logicalH = h;
            UpdateScale();
        }

        public void UpdateScale()
        {
            using (Graphics g = CreateGraphics()) DpiScale = g.DpiX / 96f;
            int w = (int)Math.Ceiling(_logicalW * DpiScale);
            int h = (int)Math.Ceiling(_logicalH * DpiScale);
            ClientSize = new Size(w, h);
            Invalidate();
        }

        /// <summary>Temporarily blanks the widget (fully transparent = invisible and click-through)
        /// without touching window visibility, e.g. while Remote Desktop is in front.</summary>
        public void SetSuppressed(bool on)
        {
            if (_suppressed == on) return;
            _suppressed = on;
            if (IsHandleCreated && Visible)
            {
                RenderLayered();
                if (!on) EnsureOnTop();
            }
        }

        /// <summary>Re-asserts topmost z-order and refreshes the layered surface so the widget never stays behind other windows.</summary>
        public void EnsureOnTop()
        {
            if (!IsHandleCreated || !Visible) return;
            if (Native.IsIconic(Handle)) Native.ShowWindow(Handle, Native.SW_SHOWNOACTIVATE);
            RenderLayered();
            Native.SetWindowPos(Handle, Native.HWND_TOPMOST, 0, 0, 0, 0,
                Native.SWP_NOMOVE | Native.SWP_NOSIZE | Native.SWP_NOACTIVATE | Native.SWP_SHOWWINDOW | Native.SWP_NOOWNERZORDER);
        }

        public void SetInterior(int mode)
        {
            if (mode < 0) mode = 0;
            if (mode > 2) mode = 2;
            if (mode == _interior) return;
            _interior = mode;
            RenderLayered();
        }

        public void SetState(double percent, bool charging)
        {
            if (Math.Abs(percent - _percent) < 0.01 && charging == _charging) return;
            _percent = percent;
            _charging = charging;
            RenderLayered();
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            // Layered window: background is fully transparent, nothing to erase.
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            RenderLayered();
        }

        private void RenderLayered()
        {
            if (!IsHandleCreated) return;
            int w = ClientSize.Width;
            int h = ClientSize.Height;
            if (w <= 0 || h <= 0) return;

            using (Bitmap bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb))
            {
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.FromArgb(0, 0, 0, 0));
                    g.CompositingMode = System.Drawing.Drawing2D.CompositingMode.SourceOver;
                    g.ScaleTransform(DpiScale, DpiScale);
                    if (!_suppressed)
                        WidgetRenderer.Draw(g, new RectangleF(0, 0, _logicalW, _logicalH), _percent, _charging, _hover || _pressed, _interior);
                }

                IntPtr screenDc = Native.GetDC(IntPtr.Zero);
                IntPtr memDc = Native.CreateCompatibleDC(screenDc);
                IntPtr hBmp = IntPtr.Zero;
                IntPtr oldBmp = IntPtr.Zero;
                try
                {
                    hBmp = bmp.GetHbitmap(Color.FromArgb(0));
                    oldBmp = Native.SelectObject(memDc, hBmp);
                    Native.POINT dst = new Native.POINT();
                    dst.X = Location.X;
                    dst.Y = Location.Y;
                    Native.SIZE size = new Native.SIZE();
                    size.CX = w;
                    size.CY = h;
                    Native.POINT src = new Native.POINT();
                    Native.BLENDFUNCTION blend = new Native.BLENDFUNCTION();
                    blend.BlendOp = Native.AC_SRC_OVER;
                    blend.BlendFlags = 0;
                    blend.SourceConstantAlpha = 255;
                    blend.AlphaFormat = Native.AC_SRC_ALPHA;
                    Native.UpdateLayeredWindow(Handle, screenDc, ref dst, ref size, memDc, ref src, 0, ref blend, Native.ULW_ALPHA);
                }
                finally
                {
                    if (oldBmp != IntPtr.Zero) Native.SelectObject(memDc, oldBmp);
                    if (hBmp != IntPtr.Zero) Native.DeleteObject(hBmp);
                    if (memDc != IntPtr.Zero) Native.DeleteDC(memDc);
                    if (screenDc != IntPtr.Zero) Native.ReleaseDC(IntPtr.Zero, screenDc);
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            RenderLayered();
        }

        protected override void OnVisibleChanged(EventArgs e)
        {
            base.OnVisibleChanged(e);
            if (Visible)
            {
                RenderLayered();
                Invalidate();
            }
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            RenderLayered();
        }



        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = true;
            Invalidate();
            base.OnMouseEnter(e);
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _pressed = true;
                _moved = false;
                _pressCursor = Cursor.Position;
                _pressLoc = Location;
                Capture = true;
                Invalidate();
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!_pressed) return;
            Point c = Cursor.Position;
            int dx = c.X - _pressCursor.X;
            int dy = c.Y - _pressCursor.Y;
            if (!_moved && (Math.Abs(dx) > 4 || Math.Abs(dy) > 4))
            {
                _moved = true;
                EventHandler h = DragStarted;
                if (h != null) h(this, EventArgs.Empty);
            }
            if (_moved) Location = new Point(_pressLoc.X + dx, _pressLoc.Y + dy);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !_pressed) return;
            _pressed = false;
            Capture = false;
            Invalidate();
            if (_moved)
            {
                EventHandler m = Moved;
                if (m != null) m(this, EventArgs.Empty);
            }
            else
            {
                EventHandler c = Clicked;
                if (c != null) c(this, EventArgs.Empty);
            }
        }
    }
}
