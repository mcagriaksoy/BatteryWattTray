// BatteryWattTray - Windows 11 system tray power monitor
// Copyright (C) 2026 Mehmet C. Aksoy
// SPDX-License-Identifier: GPL-3.0-or-later
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace BatteryWattTray
{
    internal sealed class AppContext : ApplicationContext
    {
        private readonly Settings _settings = new Settings();
        private readonly BatteryService _service;
        private NotifyIcon _tray;
        private ContextMenuStrip _menu;
        private ToolStripMenuItem _miDetails;
        private ToolStripMenuItem _miSizeParent;
        private ToolStripMenuItem[] _miSize;
        private int _widgetSize;
        private ToolStripMenuItem _miInteriorParent;
        private ToolStripMenuItem[] _miInterior;
        private int _interiorMode;
        private ToolStripMenuItem _miLanguageParent;
        private ToolStripMenuItem[] _miLang;
        private string _lang = "en";
        private ToolStripMenuItem _miStartup;
        private ToolStripMenuItem _miExit;
        private PopupForm _popup;
        private WidgetForm _widget;
        private Timer _timer;
        private IntPtr _iconHandle = IntPtr.Zero;
        private Icon _icon;
        private int _iconPct = -999;
        private bool _iconCharging;
        private bool _iconBattery = true;
        private int _traySize = 16;
        private string _trayTip = "";
        private float _scale = 1f;
        private int _tick;
        private bool _suppressed;
        private static readonly Dictionary<int, string> _procNames = new Dictionary<int, string>();
        private bool _exiting;

        public AppContext()
        {
            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) _scale = g.DpiX / 96f;
            _traySize = Native.GetSystemMetrics(Native.SM_CXSMICON);
            if (_traySize <= 0) _traySize = 16;

            _service = new BatteryService(_settings);

            _lang = _settings.Get("lang", "en");
            if (_lang != "tr") _lang = "en";
            Loc.Apply(_lang);

            // Rename migration: carry a previous "Start with Windows" entry over to the new value name.
            try { Startup.MigrateLegacy("BatteryTrack", StartupCommand()); } catch { }

            BuildMenu();
            ApplyLanguage();
            // The floating widget is the only surface; no fixed tray icon is shown.
            BuildPopup();
            BuildWidget();

            _timer = new Timer();
            _timer.Interval = 150;
            _timer.Tick += OnTick;
            _timer.Start();
        }

        // ------------------------------------------------------------------ setup

        private void BuildMenu()
        {
            _menu = new ContextMenuStrip();
            _menu.Renderer = new DarkMenuRenderer();
            _menu.ShowImageMargin = false;
            _menu.ShowCheckMargin = true;
            _menu.Font = new Font("Segoe UI", 9f);

            _miDetails = new ToolStripMenuItem();
            _miDetails.Font = new Font("Segoe UI", 9f, FontStyle.Bold);
            _miDetails.Click += delegate { ShowPopupFromTray(true); };
            _menu.Items.Add(_miDetails);
            _menu.Items.Add(new ToolStripSeparator());

            _miSizeParent = new ToolStripMenuItem();
            _miSize = new ToolStripMenuItem[WidgetRenderer.Sizes.Length];
            for (int i = 0; i < WidgetRenderer.Sizes.Length; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem();
                it.Click += delegate { SetWidgetSize(idx); };
                _miSize[i] = it;
                _miSizeParent.DropDownItems.Add(it);
            }
            StyleSubmenu(_miSizeParent);
            _menu.Items.Add(_miSizeParent);

            _miInteriorParent = new ToolStripMenuItem();
            _miInterior = new ToolStripMenuItem[3];
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                ToolStripMenuItem it = new ToolStripMenuItem();
                it.Click += delegate { SetInteriorMode(idx); };
                _miInterior[i] = it;
                _miInteriorParent.DropDownItems.Add(it);
            }
            StyleSubmenu(_miInteriorParent);
            _menu.Items.Add(_miInteriorParent);

            _miLanguageParent = new ToolStripMenuItem();
            _miLang = new ToolStripMenuItem[2];
            for (int i = 0; i < 2; i++)
            {
                string code = i == 0 ? "en" : "tr";
                ToolStripMenuItem it = new ToolStripMenuItem();
                it.Click += delegate { SetLanguage(code); };
                _miLang[i] = it;
                _miLanguageParent.DropDownItems.Add(it);
            }
            StyleSubmenu(_miLanguageParent);
            _menu.Items.Add(_miLanguageParent);

            _miStartup = new ToolStripMenuItem();
            _miStartup.Click += delegate { ToggleStartup(); };
            _menu.Items.Add(_miStartup);

            _menu.Items.Add(new ToolStripSeparator());
            _miExit = new ToolStripMenuItem();
            _miExit.Click += delegate { ExitApp(); };
            _menu.Items.Add(_miExit);

            _menu.Opening += delegate { SyncMenuChecks(); };
        }

        private void StyleSubmenu(ToolStripMenuItem parent)
        {
            parent.DropDownOpening += delegate
            {
                ToolStripDropDownMenu dm = parent.DropDown as ToolStripDropDownMenu;
                if (dm != null)
                {
                    dm.Renderer = _menu.Renderer;
                    dm.ShowCheckMargin = true;
                    dm.ShowImageMargin = false;
                    dm.BackColor = Color.FromArgb(32, 32, 36);
                }
            };
        }

        private void ApplyLanguage()
        {
            Loc.Apply(_lang);
            _miDetails.Text = Loc.P("Show details", "Ayrıntıları göster");
            _miSizeParent.Text = Loc.P("Widget size", "Widget boyutu");
            _miSize[0].Text = Loc.P("Tiny", "Çok küçük");
            _miSize[1].Text = Loc.P("Small", "Küçük");
            _miSize[2].Text = Loc.P("Medium", "Orta");
            _miSize[3].Text = Loc.P("Large", "Büyük");
            _miInteriorParent.Text = Loc.P("Transparency", "Saydamlık");
            _miInterior[0].Text = Loc.P("Transparent", "Saydam");
            _miInterior[1].Text = Loc.P("Translucent", "Yarı saydam");
            _miInterior[2].Text = Loc.P("Opaque", "Opak");
            _miLanguageParent.Text = Loc.P("Language", "Dil");
            _miLang[0].Text = "English";
            _miLang[1].Text = "Türkçe";
            _miStartup.Text = Loc.P("Start with Windows", "Windows ile başlat");
            _miExit.Text = Loc.P("Exit", "Çıkış");
            SyncMenuChecks();
            if (_popup != null && _popup.Visible) _popup.SetModel(BuildModel(_service.Latest));
        }

        private void SetLanguage(string code)
        {
            _lang = code == "tr" ? "tr" : "en";
            _settings.Set("lang", _lang);
            _settings.Save();
            ApplyLanguage();
        }

        private void BuildTray()
        {
            _tray = new NotifyIcon();
            _tray.ContextMenuStrip = _menu;
            _tray.Visible = true;
            _tray.MouseClick += OnTrayMouseClick;
            _tray.DoubleClick += delegate { ShowPopupFromTray(true); };
        }

        private void BuildPopup()
        {
            _popup = new PopupForm();
            _popup.VisibleChanged += delegate
            {
                if (!_popup.Visible) { _popup.Pinned = false; _popup.HasAnchor = false; _popup.OpenedFromTray = false; }
            };
        }

        private void BuildWidget()
        {
            _widget = new WidgetForm();
            _widgetSize = _settings.GetInt("widget_size", 1);
            bool sizeMigrated = _settings.GetBool("widget_size_v2", false);
            if (!sizeMigrated)
            {
                // Pre-v2 settings: 0=Küçük, 1=Orta, 2=Büyük are now indices 1..3.
                if (_settings.Get("widget_size", "").Length > 0) _widgetSize = _widgetSize + 1;
                else _widgetSize = 1;
                _settings.SetBool("widget_size_v2", true);
                _settings.SetInt("widget_size", _widgetSize);
                _settings.Save();
            }
            if (_widgetSize < 0 || _widgetSize >= WidgetRenderer.Sizes.Length) _widgetSize = 1;
            _widget.SetLogicalSize(WidgetRenderer.Sizes[_widgetSize][0], WidgetRenderer.Sizes[_widgetSize][1]);
            _widget.UpdateScale();
            _interiorMode = _settings.GetInt("cell_back", 0);
            if (_interiorMode < 0 || _interiorMode > 2) _interiorMode = 0;
            _widget.SetInterior(_interiorMode);
            _widget.ContextMenuStrip = _menu;
            _widget.Clicked += delegate { OnWidgetClicked(); };
            _widget.DragStarted += delegate { if (_popup.Visible && !_popup.Pinned) _popup.Hide(); };
            _widget.Moved += delegate { SaveWidgetPos(); };
            _widget.MouseEnter += delegate { OnWidgetHover(); };

            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int w = _widget.Width;
            int h = _widget.Height;
            int x = wa.Right - w - (int)(28 * _widget.DpiScale);
            int y = wa.Top + (int)(56 * _widget.DpiScale);
            if (_settings.GetBool("has_pos", false))
            {
                int sx = _settings.GetInt("widget_x", x);
                int sy = _settings.GetInt("widget_y", y);
                if (IsReachable(new Rectangle(sx, sy, w, h))) { x = sx; y = sy; }
            }
            _widget.Location = new Point(x, y);
            if (_settings.GetBool("widget_visible", true)) _widget.Visible = true;
        }

        private static bool IsReachable(Rectangle r)
        {
            // Accept any position on a physical screen (also partly over the taskbar),
            // only reject coordinates that are completely off-screen.
            Rectangle probe = new Rectangle(r.X + r.Width / 2 - 20, r.Y + r.Height / 2 - 10, 40, 20);
            Screen[] screens = Screen.AllScreens;
            for (int i = 0; i < screens.Length; i++)
                if (screens[i].Bounds.IntersectsWith(probe)) return true;
            return false;
        }

        // ------------------------------------------------------------------ model helpers

        private PopupModel BuildModel(BatteryReading r)
        {
            PopupModel m = new PopupModel();
            m.Reading = r;
            m.History = _service.GetHistory();
            string dev = _service.DeviceName;
            m.Title = string.IsNullOrEmpty(dev) ? Loc.P("Battery", "Batarya") : dev;
            m.Pinned = _popup.Pinned;
            return m;
        }

        private static string FormatCulture(double v, string fmt)
        {
            return v.ToString(fmt, CultureInfo.CurrentCulture);
        }

        private string BuildTip(BatteryReading r)
        {
            string tip;
            if (!r.HasBattery) tip = Loc.P("BatteryWattTray · no battery found", "BatteryWattTray · pil bulunamadı");
            else if (r.Charging)
            {
                tip = Loc.P("Battery ", "Pil %") + r.Percent + Loc.P("% · charging", "% · şarj");
                if (r.Watts > 0) tip += " " + FormatCulture(r.Watts, "0.0") + " W";
                if (r.TimeToFullSec > 0) tip += " · " + Loc.P("to full ", "tam dolmaya ") + Fmt.Dur(r.TimeToFullSec);
            }
            else
            {
                tip = Loc.P("Battery ", "Pil %") + r.Percent + "%";
                if (r.Watts > 0) tip += " · " + FormatCulture(r.Watts, "0.0") + " W";
                if (r.TimeRemainingSec > 0) tip += " · " + Fmt.Dur(r.TimeRemainingSec) + Loc.P(" left", " kaldı");
            }
            if (tip.Length > 63) tip = tip.Substring(0, 63);
            return tip;
        }

        // ------------------------------------------------------------------ tray

        private void OnTrayMouseClick(object sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || e.Clicks > 1) return;
            if (_popup.Visible && _popup.OpenedFromTray) { _popup.Hide(); return; }
            ShowPopupFromTray(false);
        }

        private void ShowPopupFromTray(bool pinned)
        {
            BatteryReading r = _service.Latest;
            _popup.Pinned = pinned;
            _popup.ShowAtTray(pinned, BuildModel(r));
        }

        private void UpdateTrayIcon(BatteryReading r, bool force)
        {
            int pct = r.HasBattery ? r.Percent : -1;
            if (!force && pct == _iconPct && r.Charging == _iconCharging && r.HasBattery == _iconBattery) return;
            _iconPct = pct;
            _iconCharging = r.Charging;
            _iconBattery = r.HasBattery;

            using (Bitmap bmp = Gfx.RenderTrayBitmap(_traySize, pct, r.Charging))
            {
                IntPtr h = bmp.GetHicon();
                Icon fresh = Icon.FromHandle(h);
                Icon old = _icon;
                IntPtr oldH = _iconHandle;
                _icon = fresh;
                _iconHandle = h;
                _tray.Icon = fresh;
                if (old != null) { try { old.Dispose(); } catch { } }
                if (oldH != IntPtr.Zero) Native.DestroyIcon(oldH);
            }

            string tip = BuildTip(r);
            if (tip != _trayTip)
            {
                _trayTip = tip;
                try { _tray.Text = tip; } catch { }
            }
        }

        // ------------------------------------------------------------------ widget

        private void OnWidgetHover()
        {
            if (!_widget.Visible) return;
            if (_popup.Visible && (_popup.Pinned || _popup.HasAnchor)) return;
            _popup.Pinned = false;
            _popup.ShowAtAnchor(WidgetAnchor, false, BuildModel(_service.Latest));
        }

        private Rectangle WidgetAnchor()
        {
            return (_widget != null && _widget.Visible) ? _widget.Bounds : Rectangle.Empty;
        }

        private void OnWidgetClicked()
        {
            if (_popup.Visible && _popup.Pinned && _popup.HasAnchor)
            {
                _popup.Hide();
                return;
            }
            _popup.Pinned = true;
            _popup.ShowAtAnchor(WidgetAnchor, true, BuildModel(_service.Latest));
        }

        private void SaveWidgetPos()
        {
            _settings.SetInt("widget_x", _widget.Location.X);
            _settings.SetInt("widget_y", _widget.Location.Y);
            _settings.SetBool("has_pos", true);
            _settings.Save();
        }

        private void ToggleWidget()
        {
            bool show = !_widget.Visible;
            if (show)
            {
                _widget.Visible = true;
                if (!IsReachable(_widget.Bounds))
                {
                    Rectangle wa = Screen.PrimaryScreen.WorkingArea;
                    _widget.Location = new Point(wa.Right - _widget.Width - (int)(28 * _widget.DpiScale), wa.Top + (int)(56 * _widget.DpiScale));
                }
            }
            else
            {
                if (_popup.Visible && _popup.HasAnchor) _popup.Hide();
                _widget.Visible = false;
            }
            _settings.SetBool("widget_visible", show);
            _settings.Save();
            SyncMenuChecks();
        }

        // ------------------------------------------------------------------ menu actions

        private void SetWidgetSize(int index)
        {
            if (index < 0 || index >= WidgetRenderer.Sizes.Length) return;
            _widgetSize = index;
            _settings.SetInt("widget_size", index);
            if (_widget != null)
            {
                Rectangle old = _widget.Bounds;
                int cx = old.X + old.Width / 2;
                int cy = old.Y + old.Height / 2;
                _widget.SetLogicalSize(WidgetRenderer.Sizes[index][0], WidgetRenderer.Sizes[index][1]);
                int x = cx - _widget.Width / 2;
                int y = cy - _widget.Height / 2;
                Rectangle wa = Screen.FromPoint(new Point(cx, cy)).WorkingArea;
                if (x < wa.Left) x = wa.Left;
                if (y < wa.Top) y = wa.Top;
                if (x + _widget.Width > wa.Right) x = wa.Right - _widget.Width;
                if (y + _widget.Height > wa.Bottom) y = wa.Bottom - _widget.Height;
                _widget.Location = new Point(x, y);
                if (_widget.Visible) _widget.Invalidate();
                SaveWidgetPos();
            }
            SyncMenuChecks();
        }

        private void SetInteriorMode(int mode)
        {
            if (mode < 0 || mode > 2) return;
            _interiorMode = mode;
            _settings.SetInt("cell_back", mode);
            _settings.Save();
            if (_widget != null) _widget.SetInterior(mode);
            SyncMenuChecks();
        }

        private void SyncMenuChecks()
        {
            for (int i = 0; i < _miSize.Length; i++) _miSize[i].Checked = (i == _widgetSize);
            for (int i = 0; i < _miInterior.Length; i++) _miInterior[i].Checked = (i == _interiorMode);
            for (int i = 0; i < _miLang.Length; i++) _miLang[i].Checked = ((i == 1) == (_lang == "tr"));
            _miStartup.Checked = Startup.IsEnabled();
        }

        private string StartupCommand()
        {
            if (!string.IsNullOrEmpty(Program.LauncherScript))
                return "powershell.exe -NoProfile -STA -ExecutionPolicy Bypass -WindowStyle Hidden -File \"" + Program.LauncherScript + "\"";
            return "\"" + Application.ExecutablePath + "\"";
        }

        private void ToggleStartup()
        {
            bool on = !Startup.IsEnabled();
            Startup.SetEnabled(on, StartupCommand());
            SyncMenuChecks();
        }

        private void ExitApp()
        {
            if (_exiting) return;
            _exiting = true;
            try { _timer.Stop(); _timer.Dispose(); } catch { }
            try { if (_popup != null) { _popup.Hide(); _popup.Dispose(); } } catch { }
            try { if (_widget != null) { _widget.Visible = false; _widget.Dispose(); } } catch { }
            try { if (_tray != null) { _tray.Visible = false; _tray.Dispose(); } } catch { }
            try { if (_icon != null) _icon.Dispose(); } catch { }
            if (_iconHandle != IntPtr.Zero) { try { Native.DestroyIcon(_iconHandle); } catch { } _iconHandle = IntPtr.Zero; }
            try { _settings.Save(); } catch { }
            try { _service.Dispose(); } catch { }
            ExitThread();
        }

        // ------------------------------------------------------------------ tick

        private void OnTick(object sender, EventArgs e)
        {
            if (_exiting) return;
            _tick++;
            if (_popup.Visible) _popup.UpdateAutoClose();
            if (_tick % 4 != 0) return; // refresh data a few times per second

            UpdateForegroundGuard();

            BatteryReading r = _service.Latest;
            if (_widget.Visible) _widget.SetState(r.Percent, r.Charging);
            if (_popup.Visible) _popup.SetModel(BuildModel(r));
        }

        // ------------------------------------------------------------------ foreground guard (Remote Desktop / z-order)

        private static string ProcessNameOf(uint pid)
        {
            if (pid == 0) return "";
            string name;
            if (_procNames.TryGetValue((int)pid, out name)) return name;
            try
            {
                using (Process p = Process.GetProcessById((int)pid)) name = p.ProcessName ?? "";
            }
            catch { name = ""; }
            if (_procNames.Count > 256) _procNames.Clear();
            _procNames[(int)pid] = name;
            return name;
        }

        private bool ShouldSuppressWidget()
        {
            IntPtr hWnd = Native.GetForegroundWindow();
            if (hWnd == IntPtr.Zero) return false;
            if (_widget != null && _widget.IsHandleCreated && hWnd == _widget.Handle) return false;
            if (_popup != null && _popup.IsHandleCreated && hWnd == _popup.Handle) return false;

            try
            {
                string cn = "";
                StringBuilder cls = new StringBuilder(128);
                if (Native.GetClassName(hWnd, cls, cls.Capacity) > 0) cn = cls.ToString();

                if (cn == "TscShellContainerClass" || cn == "IHWindowClass") return true;

                uint pid;
                Native.GetWindowThreadProcessId(hWnd, out pid);
                string pn = ProcessNameOf(pid);
                if (string.Equals(pn, "mstsc", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(pn, "msrdc", StringComparison.OrdinalIgnoreCase)) return true;

                // Hide while a fullscreen app/game/video covers the widget's monitor.
                if (cn == "Progman" || cn == "WorkerW" ||
                    cn == "Shell_TrayWnd" || cn == "Shell_SecondaryTrayWnd") return false;

                if (_widget != null && _widget.Visible && !Native.IsIconic(hWnd) && Native.IsWindowVisible(hWnd))
                {
                    Native.RECT r;
                    if (Native.GetWindowRect(hWnd, out r))
                    {
                        Rectangle sb = Screen.FromControl(_widget).Bounds;
                        if (r.Left <= sb.Left && r.Top <= sb.Top && r.Right >= sb.Right && r.Bottom >= sb.Bottom)
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private void UpdateForegroundGuard()
        {
            bool suppress = ShouldSuppressWidget();
            if (suppress != _suppressed)
            {
                _suppressed = suppress;
                if (suppress && _popup.Visible) _popup.Hide();
                if (_widget != null) _widget.SetSuppressed(suppress);
            }
            // Keep the widget above other topmost windows and make sure its layered surface is alive.
            // Skip while a menu is open so the widget never jumps over its own menu.
            if (_widget != null && _widget.Visible && !_suppressed && (_menu == null || !_menu.Visible))
                _widget.EnsureOnTop();
        }
    }
}
