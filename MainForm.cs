using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using Microsoft.Win32;

namespace WindowResizer;

public class MainForm : Form
{
    [DllImport("user32.dll")]
    private static extern bool GetWindowRect(IntPtr hWnd, out Rect rect);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndAfter, int left, int top, int width, int height, uint flags);

    [DllImport("user32.dll")]
    private static extern bool EnumWindows(EnumWindowsProc proc, IntPtr lParam);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern bool IsWindow(IntPtr hWnd);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder stringBuilder, int max);

    [DllImport("user32.dll")]
    private static extern int GetWindowTextLength(IntPtr hWnd);

    [DllImport("user32.dll")]
    private static extern IntPtr SetWindowsHookEx(int idHook, LowLevelKeyboardProc fn, IntPtr hMod, uint threadId);

    [DllImport("user32.dll")]
    private static extern bool UnhookWindowsHookEx(IntPtr hook);

    [DllImport("user32.dll")]
    private static extern IntPtr CallNextHookEx(IntPtr hook, int nCode, IntPtr wParam, IntPtr lParam);

    [DllImport("kernel32.dll", CharSet = CharSet.Auto)]
    private static extern IntPtr GetModuleHandle(string? name);

    [DllImport("user32.dll", CharSet = CharSet.Auto)]
    static extern int SystemParametersInfo(int uAction, int uParam, string lpvParam, int fuWinIni);

    [StructLayout(LayoutKind.Sequential)]
    private struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct KbDllHookStruct
    {
        public uint keyCode, scanCode, flags, time;
        public IntPtr extra;
    }

    private delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

    private delegate IntPtr LowLevelKeyboardProc(int nCode, IntPtr wParam, IntPtr lParam);

    private const int WhKeyboardLl = 13;
    private const int WmKeydown    = 0x0100;
    private const uint SwpNoActivate = 0x0010;
    private const uint SwpNoZOrder   = 0x0004;

    private const uint KeyW = 0x57;
    private const uint KeyA = 0x41;
    private const uint KeyS = 0x53;
    private const uint KeyD = 0x44;

    private const uint KeyI = 0x49;
    private const uint KeyJ = 0x4A;
    private const uint KeyK = 0x4B;
    private const uint KeyL = 0x4C;

    private LowLevelKeyboardProc? _hookProc;
    private IntPtr _hook   = IntPtr.Zero;
    private IntPtr _target = IntPtr.Zero;
    private bool   _active;

    private int _backgroundColorIndex;
    private readonly Color[] _backgroundColorCycles = [Color.Black, Color.FromArgb(255, 105, 180), Color.White];

    Color _currentBackground = Color.Black;
    
    private ComboBox                      _cmbWindows = null!;
    private Label                         _windowSizeLabel    = null!;
    private Label                         _windowsPositionLabel     = null!;
    private Button                        _hotkeyButton  = null!;
    private Button                        _backgroundColorButton  = null!;
    private NumericUpDown                 _nudStep    = null!;
    private Timer    _timer      = null!;

    public MainForm()
    {
        BuildUi();
        RefreshWindows();

        _timer = new Timer { Interval = 400 };
        _timer.Tick += (_, _2) => UpdateDisplay();
        _timer.Start();
    }

    private void BuildUi()
    {
        Text            = "Window Resizer";
        ClientSize      = new Size(420, 530);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox     = false;
        StartPosition   = FormStartPosition.CenterScreen;
        TopMost         = true;
        BackColor       = UiUtils.BackgroundColor;
        ForeColor       = UiUtils.ForegroundColor;
        Font            = new Font("Segoe UI", 9f);

        var top = 18;

        Controls.Add(UiUtils.BuildLabel("Fenster:", 18, top, UiUtils.ForegroundColor2));
        top += 22;

        _cmbWindows = new ComboBox
        {
            Location      = new Point(18, top),
            Width         = 320,
            DropDownStyle = ComboBoxStyle.DropDownList,
            BackColor     = UiUtils.SurfaceColor,
            ForeColor     = UiUtils.ForegroundColor,
            FlatStyle     = FlatStyle.Flat,
            MaxDropDownItems = 20
        };
        _cmbWindows.SelectedIndexChanged += OnWindowSelected;
        Controls.Add(_cmbWindows);

        var refreshWindowsButton = UiUtils.BuildButton("Refresh", 344, top - 2, 58, 28);
        refreshWindowsButton.Font    = new Font("Segoe UI", 8f);
        refreshWindowsButton.ToolTip("Fensterliste aktualisieren");
        refreshWindowsButton.Click  += (_, _2) => RefreshWindows();
        Controls.Add(refreshWindowsButton);
        top += 38;

        var infoPanel = new Panel
        {
            Location    = new Point(18, top),
            Size        = new Size(384, 50),
            BackColor   = UiUtils.PanelColor,
            BorderStyle = BorderStyle.None
        };
        UiUtils.DrawBorder(infoPanel);
        _windowSizeLabel = new Label
        {
            Text      = "Größe:     unbekannt",
            Location  = new Point(10, 8),
            AutoSize  = true,
            ForeColor = UiUtils.ForegroundColor2,
            Font      = new Font("Segoe UI", 9f)
        };
        _windowsPositionLabel = new Label
        {
            Text      = "Position:  unbekannt",
            Location  = new Point(10, 28),
            AutoSize  = true,
            ForeColor = UiUtils.ForegroundColor2,
            Font      = new Font("Segoe UI", 9f)
        };
        infoPanel.Controls.Add(_windowSizeLabel);
        infoPanel.Controls.Add(_windowsPositionLabel);
        Controls.Add(infoPanel);
        top += 62;

        Controls.Add(UiUtils.BuildLabel("Schritt:", 18, top + 4, UiUtils.ForegroundColor2));

        _nudStep = new NumericUpDown
        {
            Location    = new Point(118, top),
            Width       = 62,
            Minimum     = 1,
            Maximum     = 100,
            Value       = 1,
            BackColor   = UiUtils.SurfaceColor,
            ForeColor   = UiUtils.ForegroundColor,
            BorderStyle = BorderStyle.FixedSingle,
            TextAlign   = HorizontalAlignment.Center,
            Font        = new Font("Segoe UI", 9.5f)
        };
        Controls.Add(_nudStep);
        Controls.Add(UiUtils.BuildLabel("Pixel pro Tastendruck", 184, top + 4, UiUtils.ForegroundColor2));
        top += 38;

        Controls.Add(UiUtils.BuildLabel("Hotkeys:", 18, top, UiUtils.ForegroundColor2));
        top += 20;

        var legend = new Panel
        {
            Location    = new Point(18, top),
            Size        = new Size(384, 218),
            BackColor   = UiUtils.PanelColor
        };
        UiUtils.DrawBorder(legend);
        BuildLegend(legend);
        Controls.Add(legend);
        top += 230;

        _hotkeyButton      = UiUtils.BuildButton(" ▶ Hotkeys aktivieren", 18, top, 384, 44);
        _hotkeyButton.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        UiUtils.ApplyGreenStyle(_hotkeyButton);
        _hotkeyButton.Click += ToggleHotkeys;
        Controls.Add(_hotkeyButton);
        top += 54;
        
        _backgroundColorButton      = UiUtils.BuildButton(" 🎨 Hintergrund einfärben", 18, top, 384, 44);
        _backgroundColorButton.Font = new Font("Segoe UI", 10.5f, FontStyle.Bold);
        UiUtils.ApplyGreenStyle(_backgroundColorButton);
        _backgroundColorButton.Click += CycleWindowsBackground;
        Controls.Add(_backgroundColorButton);
        top += 54;
    }

    private static void BuildLegend(Panel panel)
    {
        var top = 12;
        
        panel.Controls.Add(new Label
        {
            Text      = "▼ Fenster verkleinern",
            Location  = new Point(12, top),
            AutoSize  = true,
            // ForeColor = UiUtils.Orange,
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold)
        });
        top += 28;

        AddKeyPair(panel, "W",  "Oben",  110,  top);
        AddKeyPair(panel, "A",  "Links", 14,  top + 28);
        AddKeyPair(panel, "S",  "Unten", 110, top + 28);
        AddKeyPair(panel, "D",  "Rechts",206, top + 28);
        top += 60;

        // Divider
        panel.Controls.Add(new Label
        {
            Location  = new Point(10, top),
            Size      = new Size(362, 1),
            BackColor = UiUtils.BorderColor
        });
        top += 12;

        panel.Controls.Add(new Label
        {
            Text      = "▲ Fenster vergrößern",
            Location  = new Point(12, top),
            AutoSize  = true,
            // ForeColor = UiUtils.Green,
            Font      = new Font("Segoe UI", 9f, FontStyle.Bold)
        });
        top += 28;

        AddKeyPair(panel, "I", "Oben",   110,  top);
        AddKeyPair(panel, "J", "Links",  14,  top + 28);
        AddKeyPair(panel, "K", "Unten",  110, top + 28);
        AddKeyPair(panel, "L", "Rechts", 206, top + 28);
        top += 62;

        panel.Controls.Add(new Label
        {
            Text      = "Obacht: Die Tasten sind nur aktiv, wenn die Hotkeys eingeschaltet sind.",
            Location  = new Point(12, top),
            AutoSize  = true,
            ForeColor = Color.FromArgb(110, 110, 120),
            Font      = new Font("Segoe UI", 7.5f, FontStyle.Italic)
        });
    }
    
    private static void AddKeyPair(Panel panel, string key, string description, int left, int top)
    {
        var keyBadge = new Label
        {
            Text        = key,
            Location    = new Point(left, top),
            Size        = new Size(26, 24),
            TextAlign   = ContentAlignment.MiddleCenter,
            BackColor   = UiUtils.SurfaceColor,
            ForeColor   = UiUtils.ForegroundColor,
            Font        = new Font("Consolas", 10f, FontStyle.Bold),
            BorderStyle = BorderStyle.FixedSingle
        };

        top += 4;
        var descriptionLabel = new Label
        {
            Text      = description,
            Location  = new Point(left + 30, top),
            AutoSize  = true,
            ForeColor = UiUtils.ForegroundColor2,
            Font      = new Font("Segoe UI", 8.5f)
        };
        panel.Controls.Add(keyBadge);
        panel.Controls.Add(descriptionLabel);
    }

    private void RefreshWindows()
    {
        var selected = _cmbWindows.SelectedItem as WindowInfo;
        _cmbWindows.Items.Clear();

        var windows = new List<WindowInfo>();
        EnumWindows((hWnd, _) =>
        {
            if (!IsWindowVisible(hWnd))
            {
                return true;
            }
            
            var windowTextLength = GetWindowTextLength(hWnd);
            if (windowTextLength == 0)
            {
                return true;
            }
            
            var stringBuilder = new StringBuilder(windowTextLength + 1);
            GetWindowText(hWnd, stringBuilder, stringBuilder.Capacity);
            var windowText = stringBuilder.ToString().Trim();
            
            // skip ourself
            if (windowText.Length <= 0 || windowText == Text)
            {
                return true;
            }
            
            windows.Add(new WindowInfo(hWnd, windowText));
            return true;
        }, IntPtr.Zero);

        windows.Sort((a, b) => string.Compare(a.ToString(), b.ToString(), StringComparison.OrdinalIgnoreCase));

        foreach (var w in windows)
        {
            _cmbWindows.Items.Add(w);
        }

        // Try to re-select previous window
        if (selected != null)
        {
            for (var i = 0; i < _cmbWindows.Items.Count; i++)
            {
                if (_cmbWindows.Items[i] is WindowInfo windowInfo && windowInfo.Handle == selected.Handle)
                {
                    _cmbWindows.SelectedIndex = i;
                    return;
                }
            }
        }

        if (_cmbWindows.Items.Count > 0)
        {
            _cmbWindows.SelectedIndex = 0;
        }
    }

    private void OnWindowSelected(object? s, EventArgs e)
    {
        if (_cmbWindows.SelectedItem is WindowInfo windowInfo)
        {
            _target = windowInfo.Handle;
        }
        UpdateDisplay();
    }

    private void UpdateDisplay()
    {
        if (_target == IntPtr.Zero || !IsWindow(_target))
        {
            _windowSizeLabel.Text = "Größe:     unbekannt";
            _windowsPositionLabel.Text  = "Position:  unbekannt";
            return;
        }
        
        if (GetWindowRect(_target, out var rect))
        {
            var width = rect.Right  - rect.Left;
            var height = rect.Bottom - rect.Top;
            _windowSizeLabel.Text = $"Größe:     {width} × {height} px";
            _windowsPositionLabel.Text  = $"Position:  X = {rect.Left},   Y = {rect.Top}";
        }
    }
    
    private void CycleWindowsBackground(object? s, EventArgs e)
    {
        if (_currentBackground == Color.Red)
        {
            _currentBackground = Color.Black;
        }
        else if (_currentBackground == Color.Black)
        {
            _currentBackground = Color.Red;
        }
        else
        {
            _currentBackground = Color.Black;
        }
        
        // Create a small black bitmap and save it as a temp file
        string path = Path.Combine(Path.GetTempPath(), "black_wallpaper.bmp");

        using (var bmp = new Bitmap(1, 1))
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(_currentBackground);
            bmp.Save(path, ImageFormat.Bmp);
        }
        
        const int SPI_SETDESKWALLPAPER = 20;
        const int SPIF_UPDATEINIFILE   = 0x01;
        const int SPIF_SENDCHANGE      = 0x02;
        
        // Set wallpaper to the black image
        SystemParametersInfo(
            SPI_SETDESKWALLPAPER,
            0,
            path,
            SPIF_UPDATEINIFILE | SPIF_SENDCHANGE
        );
    }
    
    private void ToggleHotkeys(object? s, EventArgs e)
    {
        if (_active)
        {
            DeactivateHotkeys(); 
            return;
        }

        if (_target == IntPtr.Zero || !IsWindow(_target))
        {
            MessageBox.Show(
                "Wähle zuerst ein Zielfenster aus der Liste.",
                "Kein Fenster ausgewählt.",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return;
        }

        // Install low-level keyboard hook
        _hookProc = KeyboardHook;
        _hook = SetWindowsHookEx(WhKeyboardLl, _hookProc, GetModuleHandle(null), 0);

        if (_hook == IntPtr.Zero)
        {
            MessageBox.Show(
                "Der Tastatur-Hook konnte nicht gesetzt werden.",
                "Hook-Fehler",
                MessageBoxButtons.OK,
                MessageBoxIcon.Error);
            return;
        }

        _active = true;
        UiUtils.ApplyRedStyle(_hotkeyButton);
        _hotkeyButton.Text = " ■ Hotkeys deaktivieren";
    }

    private void DeactivateHotkeys()
    {
        if (_hook != IntPtr.Zero)
        {
            UnhookWindowsHookEx(_hook);
            _hook = IntPtr.Zero;
        }
        _active = false;
        UiUtils.ApplyGreenStyle(_hotkeyButton);
        _hotkeyButton.Text = " ▶ Hotkeys aktivieren";
    }

    private IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == WmKeydown)
        {
            var ks = Marshal.PtrToStructure<KbDllHookStruct>(lParam);
            
            if (ResizeTargetWindow(ks.keyCode))
            {
                // suppress keystroke
                return 1;
            } 
        }
        
        return CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    private bool ResizeTargetWindow(uint vk)
    {
        if (!IsOurKey(vk))
        {
            return false;
        }
        
        if (_target == IntPtr.Zero || !IsWindow(_target))
        {
            return false;
        }
        
        if (!GetWindowRect(_target, out var rect))
        {
            return false;
        }

        var step = (int)_nudStep.Value;
        var left = rect.Left;
        var top = rect.Top;
        var width = rect.Right  - rect.Left;
        var height = rect.Bottom - rect.Top;

        switch (vk)
        {
            case KeyW:
                top += step; 
                height -= step;
                break;
            case KeyA: 
                left += step; 
                width -= step; 
                break;
            case KeyS:    
                height -= step;
                break;
            case KeyD:        
                width -= step;
                break;

            case KeyI:
                top -= step; 
                height += step; 
                break;
            case KeyJ:
                left -= step; 
                width += step;
                break;
            case KeyK:        
                height += step;
                break;
            case KeyL:   
                width += step;
                break;
        }

        // Safety minimum; do not make them smaller.
        if (width < 10)
        {
            width = 10;
        }
        
        if (height < 10)
        {
            height = 10;
        }

        SetWindowPos(_target, IntPtr.Zero, left, top, width, height, SwpNoActivate | SwpNoZOrder);

        // Update display on UI thread
        BeginInvoke(UpdateDisplay);
        return true;
    }

    private static bool IsOurKey(uint vk)
    {
        return vk is KeyW or KeyA or KeyS or KeyD or KeyI or KeyJ or KeyK or KeyL;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        DeactivateHotkeys();
        _timer.Stop();
        base.OnFormClosing(e);
    }
}