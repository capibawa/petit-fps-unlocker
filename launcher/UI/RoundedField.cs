namespace PetitFpsUnlocker.UI;

/// <summary>A text box inside a rounded border. The field takes over the box's anchor, margin and width.</summary>
internal class RoundedField : Panel
{
    private static int VerticalPadding => Ui.Px(5);

    /// <summary>The space left and right of the text box, together.</summary>
    public static int HorizontalPadding => 2 * Ui.Px(8);

    private readonly Transition _hover;

    /// <summary>How tall a field in <paramref name="font"/> ends up, once its text box is shown.</summary>
    public static int HeightFor(Font font)
    {
        using var box = new TextBox { BorderStyle = BorderStyle.None, Font = font };
        return box.PreferredHeight + 2 * VerticalPadding;
    }

    public RoundedField(TextBox input)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);

        Input = input;
        Anchor = input.Anchor;
        Margin = input.Margin;
        Padding = new Padding(HorizontalPadding / 2, VerticalPadding, HorizontalPadding / 2, VerticalPadding);
        // Without its border; the text box's own height only drops to that once it has a handle.
        input.BorderStyle = BorderStyle.None;
        Size = new Size(input.Width + Padding.Horizontal, input.PreferredHeight + Padding.Vertical);

        // Added once the field has its size, so the text box stretches with it.
        input.Margin = Padding.Empty;
        input.Location = new Point(Padding.Left, Padding.Top);
        input.Width = Width - Padding.Horizontal;
        input.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(input);

        input.SizeChanged += (_, _) => Height = input.Height + Padding.Vertical;
        input.GotFocus += (_, _) => Invalidate();
        input.LostFocus += (_, _) => Invalidate();

        // The border and the text box inside it each hear of the mouse on their own.
        _hover = new Transition(this);
        void UpdateHover() => _hover.Set(ClientRectangle.Contains(PointToClient(Cursor.Position)));
        MouseEnter += (_, _) => UpdateHover();
        MouseLeave += (_, _) => UpdateHover();
        input.MouseEnter += (_, _) => UpdateHover();
        input.MouseLeave += (_, _) => UpdateHover();
        UpdateColors();
    }

    protected TextBox Input { get; }

    protected virtual Color TextColor => Enabled ? Theme.Text : Theme.Muted;

    /// <summary>Shows <paramref name="text"/> over the text box and the border around it.</summary>
    public void SetToolTip(ToolTip tips, string text)
    {
        tips.SetToolTip(this, text);
        tips.SetToolTip(Input, text);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        UpdateColors();
    }

    // Clicks on the padding still go to the text box.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Input.Focus();
    }

    // Hovering darkens the border, and focus outlines it.
    protected override void OnPaint(PaintEventArgs e)
    {
        var border = !Enabled ? Theme.Border : Input.Focused ? Theme.AccentStrong : _hover.Between(Theme.Border, Theme.BorderHover);
        Theme.PaintRoundedBox(e.Graphics, this, BackColor, border, Ui.Px(Theme.Radius));
    }

    protected void UpdateColors()
    {
        BackColor = Input.BackColor = Enabled ? Theme.Surface : Theme.DisabledSurface;
        Input.ForeColor = TextColor;
        Invalidate();
    }
}
