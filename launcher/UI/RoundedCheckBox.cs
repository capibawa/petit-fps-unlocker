namespace PetitFpsUnlocker.UI;

/// <summary>A check box with a rounded box, filled with the accent colour when checked.</summary>
internal sealed class RoundedCheckBox : CheckBox
{
    private const TextFormatFlags TextFlags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;

    private bool _isHovered;

    public RoundedCheckBox()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        AutoSize = true;
        Cursor = Cursors.Hand;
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
        var (fill, border) = Checked
            ? (Enabled ? Theme.Accent : Theme.DisabledSurface, Enabled ? Theme.AccentStrong : Theme.Border)
            : (Enabled ? Theme.Surface : Theme.DisabledSurface, Enabled && (_isHovered || Focused && ShowFocusCues) ? Theme.AccentStrong : Theme.Border);
        Theme.DrawRoundedBox(graphics, box, fill, border, Ui.Px(Theme.SmallRadius));

        if (Checked)
        {
            Theme.DrawStroke(graphics, Enabled ? Theme.AccentText : Theme.Muted,
                new PointF(box.X + box.Width * 0.26f, box.Y + box.Height * 0.52f),
                new PointF(box.X + box.Width * 0.44f, box.Y + box.Height * 0.70f),
                new PointF(box.X + box.Width * 0.76f, box.Y + box.Height * 0.32f));
        }

        var textBounds = new Rectangle(Padding.Left + BoxSize + Gap, 0, Width - Padding.Left - BoxSize - Gap, Height);
        TextRenderer.DrawText(graphics, Text, Font, textBounds, Enabled ? Theme.Text : Theme.Muted, TextFlags);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        Invalidate();
    }
}
