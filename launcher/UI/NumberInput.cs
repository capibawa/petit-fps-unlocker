using System.ComponentModel;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// A numeric field without spin buttons, in a rounded border like the text fields. Type a number and press Enter
/// (or click anywhere else), or step it with the arrow keys or mouse wheel; Shift steps by 10.
/// </summary>
internal sealed class NumberInput : RoundedField
{
    private readonly int _min;
    private readonly int _max;
    private int _value;
    private bool _dimmed;

    public NumberInput(int min, int max, int value, Font font, int width)
        : base(new TextBox { Font = font, Width = width, TextAlign = HorizontalAlignment.Center, MaxLength = max.ToString().Length })
    {
        _min = min;
        _max = max;
        Anchor = AnchorStyles.Left;
        Cursor = Cursors.IBeam;

        Input.KeyPress += OnBoxKeyPress;
        Input.KeyDown += OnBoxKeyDown;
        Input.MouseWheel += OnBoxMouseWheel;
        // LostFocus, not Leave: it also fires when another window (such as the game) is clicked.
        Input.LostFocus += (_, _) => Commit(ParsedText());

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
            Input.Text = _value.ToString();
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

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        OnBoxMouseWheel(this, e);
    }

    protected override Color TextColor => Enabled && !_dimmed ? Theme.Text : Theme.Muted;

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
                Input.SelectAll();
                break;
            case Keys.Escape:
                Value = _value;
                Input.SelectAll();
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
    private int ParsedText() => int.TryParse(Input.Text, out var typed) ? typed : _value;

    // Enter commits even an unchanged value: it confirms that number as the cap.
    private void Commit(int value, bool always = false)
    {
        var changed = always || Math.Clamp(value, _min, _max) != _value;
        Value = value;
        Input.SelectionStart = Input.Text.Length;
        if (changed)
            ValueCommitted?.Invoke(_value);
    }
}
