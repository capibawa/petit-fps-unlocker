using System.ComponentModel;

namespace PetitFpsUnlocker.UI;

/// <summary>A button drawn as a rounded rectangle, or a pill, in the colours <see cref="Theme"/> gives it.</summary>
internal sealed class RoundedButton : Button
{
    private Color _fill;
    private Color _hover;
    private Color _pressed;
    private Color _border;
    private bool _isHovered;
    private bool _isPressed;
    private bool _pill;

    public RoundedButton()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        FlatStyle = FlatStyle.Flat; // sized without the 3D border's extra room
        Font = Theme.SemiBoldFont;
        Cursor = Cursors.Hand;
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

    public void SetColors(Color fill, Color hover, Color pressed, Color border, Color text)
    {
        (_fill, _hover, _pressed, _border) = (fill, hover, pressed, border);
        ForeColor = text;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var fill = !Enabled ? _fill : _isPressed ? _pressed : _isHovered ? _hover : _fill;
        var radius = Pill ? Height / 2f : Ui.Px(Theme.Radius);
        Theme.PaintRoundedBox(e.Graphics, this, fill, Focused && ShowFocusCues ? Theme.AccentStrong : _border, radius);

        var flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine;
        if (!ShowKeyboardCues)
            flags |= TextFormatFlags.HidePrefix;
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Theme.Muted, flags);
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

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        if (e.Button != MouseButtons.Left)
            return;

        _isPressed = true;
        Invalidate();
    }

    protected override void OnMouseUp(MouseEventArgs e)
    {
        base.OnMouseUp(e);
        _isPressed = false;
        Invalidate();
    }
}
