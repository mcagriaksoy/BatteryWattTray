// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace BatteryWattTray
{
    public sealed class PopupForm : Form
    {
        public bool Pinned;
        public bool OpenedFromTray;
        public bool HasAnchor;
        public Func<Rectangle> AnchorProvider;
        public float DpiScale = 1f;

        private PopupModel _model = new PopupModel();
        private bool _entered;
        private DateTime _leaveSince = DateTime.MinValue;
        private Point _trayOpenCursor;

        public PopupForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            TopMost = true;
            AutoScaleMode = AutoScaleMode.None;
            BackColor = PopupRenderer.Panel;
            Text = "BatteryWattTray";
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x08000000; // WS_EX_NOACTIVATE (hover popup must not steal focus)
                cp.ExStyle |= 0x00000080; // WS_EX_TOOLWINDOW
                return cp;
            }
        }

        public void UpdateScaleAndLayout()
        {
            using (Graphics g = CreateGraphics()) DpiScale = g.DpiX / 96f;
            float s = DpiScale;
            int w = (int)Math.Ceiling(PopupRenderer.W * s);
            int h = (int)Math.Ceiling(PopupRenderer.Height * s);
            ClientSize = new Size(w, h);
            using (GraphicsPath p = Gfx.RoundRect(new RectangleF(0, 0, w, h), PopupRenderer.Radius * s))
                Region = new Region(p);
        }

        public void ShowAtTray(bool pinned, PopupModel model)
        {
            UpdateScaleAndLayout();
            Pinned = pinned;
            OpenedFromTray = true;
            HasAnchor = false;
            AnchorProvider = null;
            Rectangle scr = Screen.FromPoint(Cursor.Position).Bounds;
            Rectangle wa = Screen.FromPoint(Cursor.Position).WorkingArea;
            float s = DpiScale;
            // hug the corner where the taskbar lives (bottom-right for the default layout)
            bool leftSide = Cursor.Position.X < scr.Left + scr.Width / 2;
            bool topSide = Cursor.Position.Y < scr.Top + scr.Height / 2;
            int x = leftSide ? wa.Left + (int)(8 * s) : wa.Right - Width - (int)(8 * s);
            int y = topSide ? wa.Top + (int)(8 * s) : wa.Bottom - Height - (int)(8 * s);
            Begin(model, new Point(x, y));
        }

        public void ShowAtAnchor(Func<Rectangle> anchorProvider, bool pinned, PopupModel model)
        {
            UpdateScaleAndLayout();
            Pinned = pinned;
            OpenedFromTray = false;
            HasAnchor = true;
            AnchorProvider = anchorProvider;
            Rectangle a = Rectangle.Empty;
            try { a = anchorProvider != null ? anchorProvider() : Rectangle.Empty; } catch { }
            if (a.IsEmpty) { a = new Rectangle(Cursor.Position.X - 1, Cursor.Position.Y - 1, 2, 2); }
            Rectangle wa = Screen.FromRectangle(a).WorkingArea;
            float s = DpiScale;
            int x = a.X + a.Width / 2 - Width / 2;
            int y = a.Y - Height - (int)(10 * s);
            if (y < wa.Top + 4) y = a.Bottom + (int)(10 * s);
            if (x < wa.Left + 4) x = wa.Left + 4;
            if (x + Width > wa.Right - 4) x = wa.Right - 4 - Width;
            Begin(model, new Point(x, y));
        }

        private void Begin(PopupModel model, Point location)
        {
            _model = model ?? new PopupModel();
            _entered = false;
            _leaveSince = DateTime.MinValue;
            _trayOpenCursor = Cursor.Position;
            Location = location;
            if (!Visible) Show();
            Invalidate();
        }

        public void SetModel(PopupModel model)
        {
            _model = model ?? new PopupModel();
            Invalidate();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.Clear(PopupRenderer.Panel);
            g.ScaleTransform(DpiScale, DpiScale);
            PopupRenderer.Draw(g, new RectangleF(0, 0, PopupRenderer.W, PopupRenderer.Height), _model);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left && e.Clicks >= 2)
            {
                Pinned = !Pinned;
                _entered = true;
                _leaveSince = DateTime.MinValue;
                Invalidate();
            }
            base.OnMouseDown(e);
        }

        public void UpdateAutoClose()
        {
            if (!Visible) return;
            if (Pinned) { _leaveSince = DateTime.MinValue; return; }

            Point c = Cursor.Position;
            bool inPopup = Bounds.Contains(c);
            bool inAnchor = false;
            if (HasAnchor && AnchorProvider != null)
            {
                try { Rectangle a = AnchorProvider(); inAnchor = !a.IsEmpty && a.Contains(c); } catch { }
            }

            if (inPopup)
            {
                _entered = true;
                _leaveSince = DateTime.MinValue;
                return;
            }

            DateTime now = DateTime.UtcNow;
            if (!_entered)
            {
                if (OpenedFromTray)
                {
                    // opened by a click on the tray icon: stay open while the cursor rests on/near the tray
                    // icon (so it can be read), close as soon as the cursor moves away without entering the popup
                    int dx = c.X - _trayOpenCursor.X;
                    int dy = c.Y - _trayOpenCursor.Y;
                    if (dx * dx + dy * dy > 60 * 60) Hide();
                }
                else if (!inAnchor)
                {
                    if (_leaveSince == DateTime.MinValue) _leaveSince = now;
                    else if ((now - _leaveSince).TotalMilliseconds > 450) Hide();
                }
                else _leaveSince = DateTime.MinValue;
                return;
            }

            if (!inAnchor)
            {
                if (_leaveSince == DateTime.MinValue) _leaveSince = now;
                else if ((now - _leaveSince).TotalMilliseconds > 380) Hide();
            }
            else _leaveSince = DateTime.MinValue;
        }
    }
}
