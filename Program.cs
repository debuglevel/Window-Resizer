using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace WindowResizer
{
    // ─────────────────────────────────────────────────────────────
    //  Entry Point
    // ─────────────────────────────────────────────────────────────
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Window Info Helper
    // ─────────────────────────────────────────────────────────────
    class WindowInfo
    {
        public IntPtr Handle { get; }
        private readonly string _title;
        public WindowInfo(IntPtr h, string t) { Handle = h; _title = t; }
        public override string ToString() => _title;
    }

    // ─────────────────────────────────────────────────────────────
    //  Main Form
    // ─────────────────────────────────────────────────────────────
    public class MainForm : Form
    {
        // ── Win32 API ────────────────────────────────────────────

        [DllImport("user32.dll")]
        static extern bool GetWindowRect(IntPtr hWnd, out RECT rect);

        [DllImport("user32.dll", SetLastError = true)]
        static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndAfter,
            int X, int Y, int W, int H, uint flags);

        [DllImport("user32.dll")]
        static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

        [DllImport("user32.dll")]
        static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        static extern int GetWindowText(IntPtr hWnd, StringBuilder sb, int max);

        [DllImport("user32.dll")]
        static extern int GetWindowTextLength(IntPtr hWnd);

        [DllImport("user32.dll")]
        static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc fn,
            IntPtr hMod, uint threadId);

        [DllImport("user32.dll")]
        static extern bool UnhookWindowsHookEx(IntPtr hook);

        [DllImport("user32.dll")]
        static extern IntPtr CallNextHookEx(IntPtr hook, int nCode,
            IntPtr wParam, IntPtr lParam);

        [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
        static extern IntPtr GetModuleHandle(string? name);

        [StructLayout(LayoutKind.Sequential)]
        struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        struct KBDLLHOOKSTRUCT
        {
            public uint vkCode, scanCode, flags, time;
            public IntPtr extra;
        }

        delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);
        delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

        const int WH_KEYBOARD_LL = 13;
        const int WM_KEYDOWN    = 0x0100;
        const uint SWP_NOACTIVATE = 0x0010;
        const uint SWP_NOZORDER   = 0x0004;

        // Virtual Key Codes
        const uint VK_W = 0x57; 
        const uint VK_A = 0x41;
        const uint VK_S = 0x53; 
        const uint VK_D = 0x44;
        
        const uint VK_I = 0x49; 
        const uint VK_J = 0x4A;
        const uint VK_K = 0x4B; 
        const uint VK_L = 0x4C;

        // ── State ────────────────────────────────────────────────

        private LowLevelKeyboardProc? _hookProc;
        private IntPtr _hook   = IntPtr.Zero;
        private IntPtr _target = IntPtr.Zero;
        private bool   _active = false;

        // ── Controls ─────────────────────────────────────────────

        private ComboBox                      _cmbWindows = null!;
        private Label                         _lblSize    = null!;
        private Label                         _lblPos     = null!;
        private Label                         _lblStatus  = null!;
        private Button                        _btnToggle  = null!;
        private NumericUpDown                 _nudStep    = null!;
        private System.Windows.Forms.Timer    _timer      = null!;

        // ── Colors ───────────────────────────────────────────────

        static readonly Color C_BG      = Color.FromArgb(24, 24, 26);
        static readonly Color C_PANEL   = Color.FromArgb(38, 38, 42);
        static readonly Color C_SURFACE = Color.FromArgb(56, 56, 62);
        static readonly Color C_FG      = Color.FromArgb(242, 242, 247);
        static readonly Color C_FG2     = Color.FromArgb(160, 160, 168);
        static readonly Color C_BLUE    = Color.FromArgb(10,  132, 255);
        static readonly Color C_GREEN   = Color.FromArgb(48,  209,  88);
        static readonly Color C_RED     = Color.FromArgb(255,  69,  58);
        static readonly Color C_ORANGE  = Color.FromArgb(255, 159,  10);
        static readonly Color C_BORDER  = Color.FromArgb(70,  70,  78);

        // ── Constructor ──────────────────────────────────────────

        public MainForm()
        {
            BuildUI();
            RefreshWindows();

            _timer = new System.Windows.Forms.Timer { Interval = 400 };
            _timer.Tick += (_, _2) => UpdateDisplay();
            _timer.Start();
        }

        // ─────────────────────────────────────────────────────────
        //  UI Construction
        // ─────────────────────────────────────────────────────────

        void BuildUI()
        {
            Text            = "Window Resizer";
            ClientSize      = new Size(420, 530);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox     = false;
            StartPosition   = FormStartPosition.CenterScreen;
            TopMost         = true;
            BackColor       = C_BG;
            ForeColor       = C_FG;
            Font            = new Font("Segoe UI", 9f);

            int y = 18;

            // ── Title ──────────────────────────────────────────
            Add(new Label
            {
                Text      = "Window Resizer",
                Font      = new Font("Segoe UI", 16f, FontStyle.Bold),
                ForeColor = C_BLUE,
                Location  = Pt(18, y),
                AutoSize  = true
            });
            Add(new Label
            {
                Text      = "v1.0",
                Font      = new Font("Segoe UI", 8f),
                ForeColor = C_FG2,
                Location  = Pt(222, y + 7),
                AutoSize  = true
            });
            y += 48;

            // ── Window Selector ────────────────────────────────
            Add(MkLabel("Zielfenster:", 18, y, C_FG2));
            y += 22;

            _cmbWindows = new ComboBox
            {
                Location      = Pt(18, y),
                Width         = 320,
                DropDownStyle = ComboBoxStyle.DropDownList,
                BackColor     = C_SURFACE,
                ForeColor     = C_FG,
                FlatStyle     = FlatStyle.Flat,
                MaxDropDownItems = 20
            };
            _cmbWindows.SelectedIndexChanged += OnWindowSelected;
            Add(_cmbWindows);

            var btnR = MkButton("↻", 344, y - 2, 58, 28);
            btnR.Font    = new Font("Segoe UI", 13f);
            btnR.ToolTip("Fensterliste aktualisieren");
            btnR.Click  += (_, _2) => RefreshWindows();
            Add(btnR);
            y += 38;

            // ── Info Display ───────────────────────────────────
            var infoPanel = new Panel
            {
                Location    = Pt(18, y),
                Size        = new Size(384, 50),
                BackColor   = C_PANEL,
                BorderStyle = BorderStyle.None
            };
            DrawBorder(infoPanel);
            _lblSize = new Label
            {
                Text      = "Größe:     —",
                Location  = Pt(10, 8),
                AutoSize  = true,
                ForeColor = C_FG2,
                Font      = new Font("Segoe UI", 9f)
            };
            _lblPos = new Label
            {
                Text      = "Position:  —",
                Location  = Pt(10, 28),
                AutoSize  = true,
                ForeColor = C_FG2,
                Font      = new Font("Segoe UI", 9f)
            };
            infoPanel.Controls.Add(_lblSize);
            infoPanel.Controls.Add(_lblPos);
            Add(infoPanel);
            y += 62;

            // ── Step Size ──────────────────────────────────────
            Add(MkLabel("Schrittweite:", 18, y + 4, C_FG2));

            _nudStep = new NumericUpDown
            {
                Location    = Pt(118, y),
                Width       = 62,
                Minimum     = 1,
                Maximum     = 100,
                Value       = 1,
                BackColor   = C_SURFACE,
                ForeColor   = C_FG,
                BorderStyle = BorderStyle.FixedSingle,
                TextAlign   = HorizontalAlignment.Center,
                Font        = new Font("Segoe UI", 9.5f)
            };
            Add(_nudStep);
            Add(MkLabel("px pro Tastendruck", 184, y + 4, C_FG2));
            y += 38;

            // ── Hotkey Legend ──────────────────────────────────
            Add(MkLabel("Tastenbelegung:", 18, y, C_FG2));
            y += 20;

            var legend = new Panel
            {
                Location    = Pt(18, y),
                Size        = new Size(384, 218),
                BackColor   = C_PANEL
            };
            DrawBorder(legend);
            BuildLegend(legend);
            Add(legend);
            y += 230;

            // ── Toggle Button ──────────────────────────────────
            _btnToggle      = MkButton("  ▶   Hotkeys aktivieren", 18, y, 384, 44);
            _btnToggle.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
            ApplyGreenStyle(_btnToggle);
            _btnToggle.Click += OnToggle;
            Add(_btnToggle);
            y += 54;

            // ── Status Bar ─────────────────────────────────────
            _lblStatus = new Label
            {
                Text      = "●  Bereit",
                Location  = Pt(18, y),
                AutoSize  = true,
                ForeColor = C_FG2,
                Font      = new Font("Segoe UI", 8.5f)
            };
            Add(_lblStatus);
        }

        void BuildLegend(Panel p)
        {
            int y = 12;

            // ─ Verkleinern ─────────────────────────────────────
            p.Controls.Add(new Label
            {
                Text      = "▼  Verkleinern  — Kante nach innen schieben",
                Location  = Pt(12, y),
                AutoSize  = true,
                ForeColor = C_ORANGE,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold)
            });
            y += 28;

            // WASD
            //   W oben
            AddKeyPair(p, "W",  "Oben",  14,  y);
            //   A links    S unten    D rechts
            AddKeyPair(p, "A",  "Links", 14,  y + 28);
            AddKeyPair(p, "S",  "Unten", 110, y + 28);
            AddKeyPair(p, "D",  "Rechts",206, y + 28);
            y += 60;

            // Divider
            p.Controls.Add(new Label
            {
                Location  = Pt(10, y),
                Size      = new Size(362, 1),
                BackColor = C_BORDER
            });
            y += 12;

            // ─ Vergrößern ──────────────────────────────────────
            p.Controls.Add(new Label
            {
                Text      = "▲  Vergrößern  — Kante nach außen ziehen",
                Location  = Pt(12, y),
                AutoSize  = true,
                ForeColor = C_GREEN,
                Font      = new Font("Segoe UI", 9f, FontStyle.Bold)
            });
            y += 28;

            // IJKL
            AddKeyPair(p, "I", "Oben",   14,  y);
            AddKeyPair(p, "J", "Links",  14,  y + 28);
            AddKeyPair(p, "K", "Unten",  110, y + 28);
            AddKeyPair(p, "L", "Rechts", 206, y + 28);
            y += 62;

            // ─ Hint ────────────────────────────────────────────
            p.Controls.Add(new Label
            {
                Text      = "Hinweis: Tasten sind nur aktiv, wenn Hotkeys eingeschaltet sind.",
                Location  = Pt(12, y),
                AutoSize  = true,
                ForeColor = Color.FromArgb(110, 110, 120),
                Font      = new Font("Segoe UI", 7.5f, FontStyle.Italic)
            });
        }

        void AddKeyPair(Panel p, string key, string desc, int x, int y)
        {
            // Key badge
            var badge = new Label
            {
                Text        = key,
                Location    = Pt(x, y),
                Size        = new Size(26, 24),
                TextAlign   = ContentAlignment.MiddleCenter,
                BackColor   = C_SURFACE,
                ForeColor   = C_FG,
                Font        = new Font("Consolas", 10f, FontStyle.Bold),
                BorderStyle = BorderStyle.FixedSingle
            };
            // Description
            var label = new Label
            {
                Text      = desc,
                Location  = Pt(x + 30, y + 4),
                AutoSize  = true,
                ForeColor = C_FG2,
                Font      = new Font("Segoe UI", 8.5f)
            };
            p.Controls.Add(badge);
            p.Controls.Add(label);
        }

        // ─────────────────────────────────────────────────────────
        //  Window List
        // ─────────────────────────────────────────────────────────

        void RefreshWindows()
        {
            var selected = _cmbWindows.SelectedItem as WindowInfo;
            _cmbWindows.Items.Clear();

            var list = new List<WindowInfo>();
            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd)) return true;
                int len = GetWindowTextLength(hWnd);
                if (len == 0) return true;
                var sb = new StringBuilder(len + 1);
                GetWindowText(hWnd, sb, sb.Capacity);
                string t = sb.ToString().Trim();
                if (t.Length > 0 && t != Text)          // skip ourselves
                    list.Add(new WindowInfo(hWnd, t));
                return true;
            }, IntPtr.Zero);

            list.Sort((a, b) => string.Compare(a.ToString(), b.ToString(),
                StringComparison.OrdinalIgnoreCase));

            foreach (var w in list)
                _cmbWindows.Items.Add(w);

            // Try to re-select previous window
            if (selected != null)
            {
                for (int i = 0; i < _cmbWindows.Items.Count; i++)
                {
                    if (_cmbWindows.Items[i] is WindowInfo wi &&
                        wi.Handle == selected.Handle)
                    {
                        _cmbWindows.SelectedIndex = i;
                        return;
                    }
                }
            }

            if (_cmbWindows.Items.Count > 0)
                _cmbWindows.SelectedIndex = 0;

            Status($"●  {list.Count} Fenster gefunden", C_FG2);
        }

        void OnWindowSelected(object? s, EventArgs e)
        {
            if (_cmbWindows.SelectedItem is WindowInfo wi)
                _target = wi.Handle;
            UpdateDisplay();
        }

        // ─────────────────────────────────────────────────────────
        //  Display Update
        // ─────────────────────────────────────────────────────────

        void UpdateDisplay()
        {
            if (_target == IntPtr.Zero || !IsWindow(_target))
            {
                _lblSize.Text = "Größe:     —";
                _lblPos.Text  = "Position:  —";
                return;
            }
            if (GetWindowRect(_target, out RECT r))
            {
                int w = r.Right  - r.Left;
                int h = r.Bottom - r.Top;
                _lblSize.Text = $"Größe:     {w} × {h} px";
                _lblPos.Text  = $"Position:  X = {r.Left},   Y = {r.Top}";
            }
        }

        // ─────────────────────────────────────────────────────────
        //  Hotkey Toggle
        // ─────────────────────────────────────────────────────────

        void OnToggle(object? s, EventArgs e)
        {
            if (_active) { Deactivate(); return; }

            if (_target == IntPtr.Zero || !IsWindow(_target))
            {
                MessageBox.Show(
                    "Bitte zuerst ein gültiges Zielfenster aus der Liste auswählen.",
                    "Kein Fenster ausgewählt",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
                return;
            }

            // Install low-level keyboard hook
            _hookProc = KeyboardHook;
            _hook = SetWindowsHookEx(WH_KEYBOARD_LL, _hookProc,
                GetModuleHandle(null), 0);

            if (_hook == IntPtr.Zero)
            {
                MessageBox.Show(
                    "Der Tastatur-Hook konnte nicht gesetzt werden.\n" +
                    "Bitte als Administrator ausführen.",
                    "Hook-Fehler",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
                return;
            }

            _active = true;
            ApplyRedStyle(_btnToggle);
            _btnToggle.Text = "  ■   Hotkeys deaktivieren";
            Status("●  Hotkeys aktiv  —  WASD = verkleinern  ·  IJKL = vergrößern", C_GREEN);
        }

        void Deactivate()
        {
            if (_hook != IntPtr.Zero)
            {
                UnhookWindowsHookEx(_hook);
                _hook = IntPtr.Zero;
            }
            _active = false;
            ApplyGreenStyle(_btnToggle);
            _btnToggle.Text = "  ▶   Hotkeys aktivieren";
            Status("●  Bereit", C_FG2);
        }

        // ─────────────────────────────────────────────────────────
        //  Low-Level Keyboard Hook
        // ─────────────────────────────────────────────────────────

        IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
        {
            if (nCode >= 0 && wParam == (IntPtr)WM_KEYDOWN)
            {
                var ks = Marshal.PtrToStructure<KBDLLHOOKSTRUCT>(lParam);
                if (ResizeTargetWindow(ks.vkCode))
                    return (IntPtr)1;           // ← suppress keystroke
            }
            return CallNextHookEx(_hook, nCode, wParam, lParam);
        }

        // ─────────────────────────────────────────────────────────
        //  Resize Logic
        //
        //  Key  │ Seite   │ Aktion
        //  ─────┼─────────┼──────────────────────────────────────
        //  W    │ Oben    │ Oberkante +step nach unten  → kleiner
        //  A    │ Links   │ Linkskante +step nach rechts → kleiner
        //  S    │ Unten   │ Unterkante -step nach oben  → kleiner
        //  D    │ Rechts  │ Rechtskante -step nach links → kleiner
        //  ─────┼─────────┼──────────────────────────────────────
        //  I    │ Oben    │ Oberkante -step nach oben   → größer
        //  J    │ Links   │ Linkskante -step nach links → größer
        //  K    │ Unten   │ Unterkante +step nach unten → größer
        //  L    │ Rechts  │ Rechtskante +step nach rechts → größer
        // ─────────────────────────────────────────────────────────

        bool ResizeTargetWindow(uint vk)
        {
            if (!IsOurKey(vk))       return false;
            if (_target == IntPtr.Zero || !IsWindow(_target)) return false;
            if (!GetWindowRect(_target, out RECT r)) return false;

            int step = (int)_nudStep.Value;
            int x = r.Left;
            int y = r.Top;
            int w = r.Right  - r.Left;
            int h = r.Bottom - r.Top;

            switch (vk)
            {
                // ── Verkleinern ──────────────────────────────
                case VK_W: y += step;  h -= step; break;  // Oben ↓
                case VK_A: x += step;  w -= step; break;  // Links →
                case VK_S:             h -= step; break;  // Unten ↑
                case VK_D:             w -= step; break;  // Rechts ←

                // ── Vergrößern ───────────────────────────────
                case VK_I: y -= step;  h += step; break;  // Oben ↑
                case VK_J: x -= step;  w += step; break;  // Links ←
                case VK_K:             h += step; break;  // Unten ↓
                case VK_L:             w += step; break;  // Rechts →
            }

            // Safety minimum
            if (w < 10) w = 10;
            if (h < 10) h = 10;

            SetWindowPos(_target, IntPtr.Zero, x, y, w, h,
                SWP_NOACTIVATE | SWP_NOZORDER);

            // Update display on UI thread
            BeginInvoke(new Action(UpdateDisplay));
            return true;
        }

        static bool IsOurKey(uint vk) =>
            vk == VK_W || vk == VK_A || vk == VK_S || vk == VK_D ||
            vk == VK_I || vk == VK_J || vk == VK_K || vk == VK_L;

        // ─────────────────────────────────────────────────────────
        //  Cleanup
        // ─────────────────────────────────────────────────────────

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            Deactivate();
            _timer?.Stop();
            base.OnFormClosing(e);
        }

        // ─────────────────────────────────────────────────────────
        //  UI Helpers
        // ─────────────────────────────────────────────────────────

        void Add(Control c) => Controls.Add(c);

        static Point Pt(int x, int y) => new Point(x, y);

        static Label MkLabel(string text, int x, int y, Color color) => new Label
        {
            Text      = text,
            Location  = Pt(x, y),
            AutoSize  = true,
            ForeColor = color
        };

        Button MkButton(string text, int x, int y, int w, int h)
        {
            var btn = new Button
            {
                Text      = text,
                Location  = Pt(x, y),
                Size      = new Size(w, h),
                FlatStyle = FlatStyle.Flat,
                BackColor = C_SURFACE,
                ForeColor = C_FG,
                Cursor    = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleLeft
            };
            btn.FlatAppearance.BorderColor = C_BORDER;
            btn.FlatAppearance.MouseOverBackColor  = Color.FromArgb(72, 72, 80);
            btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(50, 50, 56);
            return btn;
        }

        static void ApplyGreenStyle(Button btn)
        {
            btn.BackColor = Color.FromArgb(22, 80, 30);
            btn.FlatAppearance.BorderColor         = Color.FromArgb(48, 160, 68);
            btn.FlatAppearance.MouseOverBackColor  = Color.FromArgb(30, 100, 40);
            btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(16, 60, 22);
        }

        static void ApplyRedStyle(Button btn)
        {
            btn.BackColor = Color.FromArgb(90, 22, 22);
            btn.FlatAppearance.BorderColor         = Color.FromArgb(200, 60, 48);
            btn.FlatAppearance.MouseOverBackColor  = Color.FromArgb(110, 30, 30);
            btn.FlatAppearance.MouseDownBackColor  = Color.FromArgb(70, 16, 16);
        }

        // Draw a 1px border around a panel using its Paint event
        static void DrawBorder(Panel p)
        {
            p.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(70, 70, 78), 1);
                e.Graphics.DrawRectangle(pen, 0, 0, p.Width - 1, p.Height - 1);
            };
        }

        void Status(string msg, Color color)
        {
            _lblStatus.Text      = msg;
            _lblStatus.ForeColor = color;
        }
    }

    // ─────────────────────────────────────────────────────────────
    //  Button extension for tooltip
    // ─────────────────────────────────────────────────────────────
    static class ControlExtensions
    {
        static readonly ToolTip _tt = new ToolTip();
        public static void ToolTip(this Control c, string text) =>
            _tt.SetToolTip(c, text);
    }
}
