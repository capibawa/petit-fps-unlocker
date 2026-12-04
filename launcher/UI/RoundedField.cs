namespace PetitFpsUnlocker.UI;

/// <summary>
/// Puts a borderless text box inside a rounded border, in the accent colour while it has focus. The field takes
/// the text box's place in the layout: its anchor and margin, and its width plus the padding around it.
/// </summary>
internal class RoundedField : Panel
{
    private static int VerticalPadding => Ui.Px(5);

    /// <summary>The space left and right of the text box, together.</summary>
    public static int HorizontalPadding => 2 * Ui.Px(8);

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
        UpdateColors();
    }

    protected TextBox Input { get; }

    /// <summary>The colour of the text, which <see cref="UpdateColors"/> applies.</summary>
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

    protected override void OnPaint(PaintEventArgs e) =>
        Theme.PaintRoundedBox(e.Graphics, this, BackColor, Input.Focused ? Theme.AccentStrong : Theme.Border, Ui.Px(Theme.Radius));

    protected void UpdateColors()
    {
        BackColor = Input.BackColor = Enabled ? Theme.Surface : Theme.DisabledSurface;
        Input.ForeColor = TextColor;
        Invalidate();
    }
}
