using System.ComponentModel;

namespace PetitFpsUnlocker.UI;

/// <summary>A button drawn as a rounded rectangle, or a pill, in the colours <see cref="Theme"/> gives it.</summary>
internal sealed class RoundedButton : Button
{
    private Color _fill;
    private Color _hoverFill;
    private Color _pressed;
    // At rest and hovered; none to match the fill.
    private (Color Normal, Color Hover)? _border;
    private readonly Transition _hover;
    private readonly Transition _press;
    private bool _pill;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat; // sized without the 3D border's extra room
        Font = Theme.SemiBoldFont;
        Cursor = Cursors.Hand;
        _hover = new Transition(this);
        // Quicker than hovering, so a click shows at once.
        _press = new Transition(this, 100, easing: Easing.Out);
    }

    /// <summary>Fully rounded ends instead of rounded corners.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Pill
    {
        get => _pill;
        set
        {
            _pill = value;
            Invalidate();
        }
    }

    /// <summary>Its fill at rest, hovered and pressed, and its text. The border matches the fill unless given.</summary>
    public void SetColors(Color fill, Color hover, Color pressed, Color text, (Color Normal, Color Hover)? border = null)
    {
        (_fill, _hoverFill, _pressed, _border) = (fill, hover, pressed, border);
        ForeColor = text;
        Invalidate();
    }

    /// <summary>
    /// <paramref name="rest"/>, <paramref name="hover"/> or <paramref name="pressed"/>, by its state, blended while that
    /// changes.
    /// </summary>
    public Color StateColor(Color rest, Color hover, Color pressed) =>
        Transition.Blend(_hover.Between(rest, hover), pressed, _press.Value);

    protected override void OnPaint(PaintEventArgs e)
    {
        // Disabled, it's outlined and faded like any other control.
        var fill = Enabled ? StateColor(_fill, _hoverFill, _pressed) : Theme.DisabledSurface;
        var border = !Enabled ? Theme.Border : _border is { } outline ? _hover.Between(outline.Normal, outline.Hover) : fill;
        var radius = Pill ? Height / 2f : Ui.Px(Theme.Radius);
        Theme.PaintRoundedBox(e.Graphics, this, fill, border, radius);

        // A chip's row draws the selection over it, and the focus ring goes over that.
        var row = Parent as ChipRow;
        row?.PaintSelection(e.Graphics, this);
        if (Focused && ShowFocusCues)
            Theme.DrawRoundedBox(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f), Color.Transparent, Theme.AccentStrong, radius);

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (!ShowKeyboardCues)
            flags |= TextFormatFlags.HidePrefix;
        var text = !Enabled ? Theme.Muted : row?.TextColor(this) ?? ForeColor;
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, text, flags);
    }

    // A button disabled by its own click never hears the mouse go up.
    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        _press.Jump(false);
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        _press.Set(true);
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _press.Set(false);
    }
}
