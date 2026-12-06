using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// A small coloured dot, for the status line. Its colour is its <see cref="Control.ForeColor"/>. It sits
/// <see cref="Inset"/> in from each edge, leaving room for the halo <see cref="Ripple"/> sends out.
/// </summary>
internal sealed class StatusDot : Control
{
    private readonly Transition _ripple;

    public StatusDot()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Size = new Size(Diameter + 2 * Inset, Diameter + 2 * Inset);
        _ripple = new Transition(this, 700);
    }

    /// <summary>
    /// The room around the dot, for its halo: a control's default margin, unscaled, so the dot can stand in for that
    /// margin and stay in line with the rows around it.
    /// </summary>
    public const int Inset = 3;

    private static int Diameter => Ui.Px(9);

    /// <summary>Sends a soft halo out from the dot once, fading as it spreads.</summary>
    public void Ripple() => _ripple.Replay();

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        var center = new PointF((Width - 1) / 2f, (Height - 1) / 2f);

        var radius = (Diameter - 1) / 2f;
        if (_ripple.Value is > 0 and < 1)
        {
            // A soft halo behind the dot, swelling out to the edge of the room as it fades.
            var spread = _ripple.Value;
            using var halo = new SolidBrush(Color.FromArgb((int)(110 * (1 - spread)), ForeColor));
            var outer = radius + Inset * MathF.Min(1, spread * 2);
            e.Graphics.FillEllipse(halo, center.X - outer, center.Y - outer, 2 * outer, 2 * outer);
        }

        using var brush = new SolidBrush(ForeColor);
        e.Graphics.FillEllipse(brush, center.X - radius, center.Y - radius, 2 * radius, 2 * radius);
    }

    protected override void OnForeColorChanged(EventArgs e)
    {
        base.OnForeColorChanged(e);
        Invalidate();
    }
}
