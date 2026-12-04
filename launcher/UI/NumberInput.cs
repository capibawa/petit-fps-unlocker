using System.ComponentModel;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// A numeric field without spin buttons. Type a number and press Enter (or click anywhere else), or
/// step it with the arrow keys or mouse wheel; Shift steps by 10.
/// </summary>
/// <remarks>
/// The text box itself has no border: this control draws a rounded one around it, in the accent colour
/// while it has focus.
/// </remarks>
internal sealed class NumberInput : Control
{
    private readonly TextBox _box;
    private readonly int _min;
    private readonly int _max;
    private int _value;
    private bool _dimmed;

    public NumberInput(int min, int max, int value, Font font, int width)
    {
        _min = min;
        _max = max;

        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        BackColor = Theme.Surface;
        Cursor = Cursors.IBeam;
        Anchor = AnchorStyles.Left;

        _box = new TextBox
        {
            BorderStyle = BorderStyle.None,
            BackColor = Theme.Surface,
            Font = font,
            ForeColor = Theme.Text,
            TextAlign = HorizontalAlignment.Center,
            MaxLength = max.ToString().Length,
            Width = width,
        };
        _box.KeyPress += OnBoxKeyPress;
        _box.KeyDown += OnBoxKeyDown;
        _box.MouseWheel += OnBoxMouseWheel;
        // LostFocus, not Leave: it also fires when another window (such as the game) is clicked.
        _box.LostFocus += (_, _) => Commit(ParsedText());
        _box.GotFocus += (_, _) => Invalidate();
        _box.LostFocus += (_, _) => Invalidate();

        var padding = new Size(Ui.Px(10), Ui.Px(5));
        _box.Location = new Point(padding.Width, padding.Height);
        Size = new Size(_box.Width + 2 * padding.Width, _box.Height + 2 * padding.Height);
        Controls.Add(_box);

        Value = value;
    }

    /// <summary>Raised when the user changes the value; setting <see cref="Value"/> does not raise it.</summary>
    public event Action<int>? ValueCommitted;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Value
    {
        get => _value;
        set
        {
            _value = Math.Clamp(value, _min, _max);
            _box.Text = _value.ToString();
        }
    }

    /// <summary>Greys the number out, to show it is kept but not in effect.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Dimmed
    {
        get => _dimmed;
        set
        {
            _dimmed = value;
            UpdateColors();
        }
    }

    /// <summary>Shows <paramref name="text"/> over the number and the border around it.</summary>
    public void SetToolTip(ToolTip tips, string text)
    {
        tips.SetToolTip(this, text);
        tips.SetToolTip(_box, text);
    }

    // Clicks on the padding around the number still go to it.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        _box.Focus();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        OnBoxMouseWheel(this, e);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        UpdateColors();
    }

    protected override void OnPaint(PaintEventArgs e) =>
        Theme.PaintRoundedBox(e.Graphics, this, _box.BackColor, _box.Focused ? Theme.AccentStrong : Theme.Border, Ui.Px(Theme.Radius));

    private void UpdateColors()
    {
        _box.BackColor = Enabled ? Theme.Surface : Theme.DisabledSurface;
        _box.ForeColor = Enabled && !_dimmed ? Theme.Text : Theme.Muted;
        Invalidate();
    }

    private void OnBoxKeyPress(object? sender, KeyPressEventArgs e)
    {
        if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar))
            e.Handled = true;
    }

    private void OnBoxKeyDown(object? sender, KeyEventArgs e)
    {
        var step = e.Shift ? 10 : 1;
        switch (e.KeyCode)
        {
            case Keys.Up:
                Commit(_value + step);
                break;
            case Keys.Down:
                Commit(_value - step);
                break;
            case Keys.Enter:
                Commit(ParsedText(), always: true);
                _box.SelectAll();
                break;
            case Keys.Escape:
                Value = _value;
                _box.SelectAll();
                break;
            default:
                return;
        }

        e.SuppressKeyPress = e.Handled = true;
    }

    private void OnBoxMouseWheel(object? sender, MouseEventArgs e)
    {
        var step = ModifierKeys.HasFlag(Keys.Shift) ? 10 : 1;
        Commit(_value + Math.Sign(e.Delta) * step);
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;
    }

    // Anything that doesn't parse (empty, pasted text) falls back to the current value.
    private int ParsedText() => int.TryParse(_box.Text, out var typed) ? typed : _value;

    // Enter commits even an unchanged value: it confirms that number as the cap.
    private void Commit(int value, bool always = false)
    {
        var changed = always || Math.Clamp(value, _min, _max) != _value;
        Value = value;
        _box.SelectionStart = _box.Text.Length;
        if (changed)
            ValueCommitted?.Invoke(_value);
    }
}
