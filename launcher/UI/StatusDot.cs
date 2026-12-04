using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>A small coloured dot, for the status line. Its colour is its <see cref="Control.ForeColor"/>.</summary>
internal sealed class StatusDot : Control
{
    public StatusDot()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(Ui.Px(9), Ui.Px(9));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var brush = new SolidBrush(ForeColor);
        e.Graphics.FillEllipse(brush, 0, 0, Width - 1, Height - 1);
    }

    protected override void OnForeColorChanged(EventArgs e)
    {
        base.OnForeColorChanged(e);
        Invalidate();
    }
}
