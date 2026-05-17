using System.Drawing;
using System.Windows.Forms;

namespace WindowResizer;

public static class UiUtils
{
    public static readonly Color BackgroundColor      = Color.WhiteSmoke;
    public static readonly Color PanelColor = Color.WhiteSmoke;
    public static readonly Color SurfaceColor = Color.Silver;
    public static readonly Color ForegroundColor = Color.Black;
    public static readonly Color ForegroundColor2     = Color.Black;
    public static readonly Color Blue = Color.Blue;
    public static readonly Color Green = Color.DarkOliveGreen;
    private static readonly Color Red = Color.Red;
    public static readonly Color Orange = Color.DarkOrange;
    public static readonly Color BorderColor = Color.Gray;

    public static void ToolTip(this Control control, string text)
    {
        new ToolTip().SetToolTip(control, text);
    }

    public static Label BuildLabel(string text, int left, int top, Color color)
    {
        return new Label
        {
            Text = text,
            Location = new Point(left, top),
            AutoSize = true,
            ForeColor = color
        };
    }

    public static Button BuildButton(string text, int left, int top, int width, int height)
    {
        var button = new Button
        {
            Text      = text,
            Location  = new Point(left, top),
            Size      = new Size(width, height),
            FlatStyle = FlatStyle.Flat,
            BackColor = SurfaceColor,
            ForeColor = ForegroundColor,
            Cursor    = Cursors.Hand,
            TextAlign = ContentAlignment.MiddleLeft
        };
        button.FlatAppearance.BorderColor = BorderColor;
        button.FlatAppearance.MouseOverBackColor  = Color.FromArgb(72, 72, 80);
        button.FlatAppearance.MouseDownBackColor  = Color.FromArgb(50, 50, 56);
        return button;
    }

    public static void DrawBorder(Panel panel)
    {
        panel.Paint += (s, e) =>
        {
            using var pen = new Pen(Color.FromArgb(70, 70, 78), 1);
            e.Graphics.DrawRectangle(pen, 0, 0, panel.Width - 1, panel.Height - 1);
        };
    }

    public static void ApplyGreenStyle(Button button)
    {
        button.BackColor = Color.DarkOliveGreen;
        button.FlatAppearance.BorderColor         = Color.DarkOliveGreen;
        button.FlatAppearance.MouseOverBackColor  = Color.DarkOliveGreen;
        button.FlatAppearance.MouseDownBackColor  = Color.DarkOliveGreen;
    }

    public static void ApplyRedStyle(Button button)
    {
        button.BackColor = Color.LightSalmon;
        button.FlatAppearance.BorderColor         = Color.LightSalmon;
        button.FlatAppearance.MouseOverBackColor  = Color.LightSalmon;
        button.FlatAppearance.MouseDownBackColor  = Color.LightSalmon;
    }
}