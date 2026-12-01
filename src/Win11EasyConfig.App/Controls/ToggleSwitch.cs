using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Win11EasyConfig.App.Controls;

/// <summary>自绘开关。不用 CheckBox 皮肤方案，避免 AOT 裁剪后 VisualStyleRenderer 行为差异。</summary>
public sealed class ToggleSwitch : Control
{
    private bool _checked;
    private bool _hover;

    public ToggleSwitch()
    {
        SetStyle(
            ControlStyles.UserPaint
            | ControlStyles.AllPaintingInWmPaint
            | ControlStyles.OptimizedDoubleBuffer
            | ControlStyles.ResizeRedraw
            | ControlStyles.SupportsTransparentBackColor,
            true);

        Size = new Size(52, 28);
        Cursor = Cursors.Hand;
        BackColor = Color.Transparent;
        TabStop = true;
    }

    public event EventHandler? CheckedChanged;

    [System.ComponentModel.DefaultValue(false)]
    public bool Checked
    {
        get => _checked;
        set
        {
            if (_checked == value)
            {
                return;
            }

            _checked = value;
            Invalidate();
            CheckedChanged?.Invoke(this, EventArgs.Empty);
        }
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        if (Enabled)
        {
            Focus();
            Checked = !Checked;
        }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover = false;
        Invalidate();
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyCode == Keys.Space)
        {
            Checked = !Checked;
            e.Handled = true;
        }

        base.OnKeyDown(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;

        int height = Height - 4;
        int width = Math.Min(Width - 4, (int)(height * 1.9));
        var track = new Rectangle(2, 2, width, height);

        Color trackColor = !Enabled
            ? Color.FromArgb(232, 232, 232)
            : Checked
                ? (_hover ? Color.FromArgb(0, 100, 190) : Color.FromArgb(0, 120, 212))
                : (_hover ? Color.FromArgb(180, 180, 180) : Color.FromArgb(205, 205, 205));

        using (GraphicsPath path = RoundRect(track, height / 2))
        using (var brush = new SolidBrush(trackColor))
        {
            g.FillPath(brush, path);
        }

        int diameter = height - 6;
        int knobX = Checked ? track.Right - diameter - 3 : track.Left + 3;

        using (var knob = new SolidBrush(Enabled ? Color.White : Color.FromArgb(250, 250, 250)))
        {
            g.FillEllipse(knob, knobX, track.Top + 3, diameter, diameter);
        }

        if (Focused)
        {
            using var pen = new Pen(Color.FromArgb(0, 120, 212)) { DashStyle = DashStyle.Dot };
            g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
        }
    }

    private static GraphicsPath RoundRect(Rectangle rect, int radius)
    {
        int diameter = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
        path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
        path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }
}
