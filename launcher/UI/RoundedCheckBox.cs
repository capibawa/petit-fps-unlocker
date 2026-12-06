namespace PetitFpsUnlocker.UI;

/// <summary>A check box with a rounded box, filled with the accent colour when checked.</summary>
internal sealed class RoundedCheckBox : CheckBox
{
    private const TextFormatFlags TextFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

    // The fill fades in, and the tick draws itself in over part of that time.
    private const int FillMs = 200;
    private const int TickDelayMs = 15;
    private const int TickMs = 150;

    private readonly Transition _check;
    private readonly Transition _hover;

    public RoundedCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        Cursor = Cursors.Hand;
        _check = new Transition(this, FillMs, easing: Easing.Linear);
        _hover = new Transition(this);
    }

    private static int BoxSize => Ui.Px(16);
    private static int Gap => Ui.Px(8);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var text = TextRenderer.MeasureText(Text, Font, Size.Empty, TextFlags);
        return new Size(BoxSize + Gap + text.Width + 1, Math.Max(BoxSize, text.Height) + Ui.Px(4)) + Padding.Size;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var graphics = e.Graphics;
        graphics.Clear(Parent?.BackColor ?? Theme.Background);

        var box = new RectangleF(Padding.Left + 0.5f, (Height - BoxSize) / 2f + 0.5f, BoxSize - 1, BoxSize - 1);
        // Hovering tints an empty box and lightens a checked one. Keyboard focus outlines it, darker when checked, as its
        // border is the accent already.
        var focused = Focused && ShowFocusCues;
        var (emptyFill, emptyBorder) = Enabled
            ? (_hover.Between(Theme.Surface, Theme.SurfaceHover), focused ? Theme.AccentStrong : _hover.Between(Theme.Border, Theme.BorderHover))
            : (Theme.DisabledSurface, Theme.Border);
        var (checkedFill, checkedBorder) = Enabled
            ? (_hover.Between(Theme.Accent, Theme.AccentHover), focused ? Theme.AccentText : Theme.AccentStrong)
            : (Theme.DisabledSurface, Theme.Border);
        Theme.DrawRoundedBox(graphics, box,
            _check.Between(emptyFill, checkedFill), _check.Between(emptyBorder, checkedBorder), Ui.Px(Theme.SmallRadius));

        var drawn = Math.Clamp((_check.Value * FillMs - TickDelayMs) / TickMs, 0, 1);
        if (drawn > 0)
        {
            Theme.DrawStroke(graphics, Enabled ? Theme.AccentText : Theme.Muted, PartOfLine(drawn,
                new PointF(box.X + box.Width * 0.26f, box.Y + box.Height * 0.52f),
                new PointF(box.X + box.Width * 0.44f, box.Y + box.Height * 0.70f),
                new PointF(box.X + box.Width * 0.76f, box.Y + box.Height * 0.32f)));
        }

        var textBounds = new Rectangle(Padding.Left + BoxSize + Gap, 0, Width - Padding.Left - BoxSize - Gap, Height);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, Enabled ? Theme.Text : Theme.Muted, TextFlags);
    }

    // The first <paramref name="amount"/> of the line through <paramref name="points"/>, by length.
    private static PointF[] PartOfLine(float amount, params PointF[] points)
    {
        static float Distance(PointF a, PointF b) => MathF.Sqrt((b.X - a.X) * (b.X - a.X) + (b.Y - a.Y) * (b.Y - a.Y));

        var left = amount * points.Zip(points.Skip(1), Distance).Sum();
        var part = new List<PointF> { points[0] };
        for (var i = 1; i < points.Length; i++)
        {
            var length = Distance(points[i - 1], points[i]);
            if (left >= length)
            {
                part.Add(points[i]);
                left -= length;
                continue;
            }

            var along = left / length;
            part.Add(new PointF(points[i - 1].X + (points[i].X - points[i - 1].X) * along,
                points[i - 1].Y + (points[i].Y - points[i - 1].Y) * along));
            break;
        }
        return [.. part];
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        _check.Set(Checked);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover.Set(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover.Set(false);
    }
}
