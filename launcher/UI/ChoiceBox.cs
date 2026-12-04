using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// A drop-down for picking one of a few items, drawn entirely by the theme: a rounded box showing the selected
/// item and a chevron. Click it (or press Enter, Space, F4 or Alt+Down) to pick from a menu; the arrow keys and
/// mouse wheel step through the items without opening it.
/// </summary>
internal sealed class ChoiceBox : Control
{
    private const TextFormatFlags TextFlags =
        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;

    private readonly IReadOnlyList<string> _items;
    private int _selectedIndex;
    private bool _isHovered;
    // When the menu last closed because this box was clicked.
    private long? _menuDismissedAt;

    public ChoiceBox(IReadOnlyList<string> items, int selectedIndex)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;

        _items = items;
        _selectedIndex = selectedIndex;
        Height = RoundedField.HeightFor(Font);
    }

    /// <summary>Raised when the user picks a different item.</summary>
    public event Action<int>? SelectedIndexChanged;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int SelectedIndex => _selectedIndex;

    // How far the text sits in from the box's left edge; the open list lines its text up with it.
    private static int TextInset => Ui.Px(10);
    private static int ArrowWidth => Ui.Px(28);

    // The menu closes as the mouse goes down, before this box hears of it: such a click was meant to close it.
    private bool MenuJustClosedHere => Environment.TickCount64 - _menuDismissedAt <= SystemInformation.DoubleClickTime;

    protected override void OnPaint(PaintEventArgs e)
    {
        var border = Focused || _isHovered && Enabled ? Theme.AccentStrong : Theme.Border;
        Theme.PaintRoundedBox(e.Graphics, this, Enabled ? Theme.Surface : Theme.DisabledSurface, border, Ui.Px(Theme.Radius));

        var text = new Rectangle(TextInset, 0, Width - TextInset - ArrowWidth, Height);
        TextRenderer.DrawText(e.Graphics, _items[_selectedIndex], Font, text, Enabled ? Theme.Text : Theme.Muted, TextFlags);

        var center = new PointF(Width - ArrowWidth / 2f, Height / 2f);
        var half = Ui.Px(4);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using var pen = new Pen(Enabled ? Theme.Muted : Theme.Border, Ui.Px(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };
        e.Graphics.DrawLines(pen, [
            new PointF(center.X - half, center.Y - half / 2f),
            new PointF(center.X, center.Y + half / 2f),
            new PointF(center.X + half, center.Y - half / 2f),
        ]);
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Focus();
        if (e.Button == MouseButtons.Left && !MenuJustClosedHere)
            OpenMenu();
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        Step(-Math.Sign(e.Delta));
        if (e is HandledMouseEventArgs handled)
            handled.Handled = true;
    }

    protected override bool IsInputKey(Keys keyData) =>
        (keyData & Keys.KeyCode) is Keys.Up or Keys.Down || base.IsInputKey(keyData);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        switch (e.KeyCode)
        {
            case Keys.Down when e.Alt:
            case Keys.Enter or Keys.Space or Keys.F4:
                OpenMenu();
                break;
            case Keys.Up:
                Step(-1);
                break;
            case Keys.Down:
                Step(1);
                break;
            default:
                return;
        }
        e.Handled = e.SuppressKeyPress = true;
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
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

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        Invalidate();
    }

    private void OpenMenu()
    {
        var list = new ChoiceList(_items, _selectedIndex, Font, Width - 2);
        var menu = new ToolStripDropDown { Padding = new Padding(1) };
        Theme.Style(menu);
        menu.Items.Add(new ToolStripControlHost(list) { AutoSize = false, Size = list.Size, Margin = Padding.Empty, Padding = Padding.Empty });

        list.Picked += index =>
        {
            menu.Close();
            Pick(index);
        };
        menu.Opened += (_, _) => list.Focus();
        menu.Closed += (_, e) =>
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && ClientRectangle.Contains(PointToClient(Cursor.Position)))
                _menuDismissedAt = Environment.TickCount64;
            BeginInvoke(menu.Dispose);
        };
        menu.Show(this, new Point(0, Height + Ui.Px(2)));
    }

    private void Step(int delta) => Pick(Math.Clamp(_selectedIndex + delta, 0, _items.Count - 1));

    private void Pick(int index)
    {
        if (index == _selectedIndex)
            return;

        _selectedIndex = index;
        Invalidate();
        SelectedIndexChanged?.Invoke(index);
    }

    /// <summary>
    /// The open list: one row per item, as wide as the box and with the text where the box shows it. Drawn here
    /// rather than built from menu items, which size and place their text their own way.
    /// </summary>
    private sealed class ChoiceList : Control
    {
        private readonly IReadOnlyList<string> _items;
        private readonly int _selectedIndex;
        private readonly Font _selectedFont;
        private readonly int _rowHeight;
        private int _hotIndex;

        // Space above the first row and below the last.
        private static int EdgePadding => Ui.Px(3);

        public ChoiceList(IReadOnlyList<string> items, int selectedIndex, Font font, int width)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.Selectable, true);
            _items = items;
            _selectedIndex = _hotIndex = selectedIndex;
            Font = font;
            _selectedFont = new Font(font, FontStyle.Bold);
            _rowHeight = TextRenderer.MeasureText("Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height + Ui.Px(8);
            Size = new Size(width, _rowHeight * items.Count + 2 * EdgePadding);
            Cursor = Cursors.Hand;
        }

        public event Action<int>? Picked;

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Surface);
            for (var index = 0; index < _items.Count; index++)
            {
                var row = RowBounds(index);
                if (index == _hotIndex)
                {
                    e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                    using var path = Theme.RoundedRectangle(Rectangle.Inflate(row, -Ui.Px(3), 0), Ui.Px(Theme.SmallRadius));
                    using var brush = new SolidBrush(Theme.AccentSoft);
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.SmoothingMode = SmoothingMode.Default;
                }

                // Lined up with the text in the box; the list starts 1px further in, inside its border.
                var text = row with { X = TextInset - 1, Width = row.Width - TextInset };
                TextRenderer.DrawText(e.Graphics, _items[index], index == _selectedIndex ? _selectedFont : Font, text, Theme.Text, TextFlags);
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            SetHot(IndexAt(e.Location));
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button == MouseButtons.Left && IndexAt(e.Location) is var index and >= 0)
                Picked?.Invoke(index);
        }

        protected override bool IsInputKey(Keys keyData) =>
            (keyData & Keys.KeyCode) is Keys.Up or Keys.Down or Keys.Enter || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            switch (e.KeyCode)
            {
                case Keys.Up:
                    SetHot(Math.Max(0, _hotIndex - 1));
                    break;
                case Keys.Down:
                    SetHot(Math.Min(_items.Count - 1, _hotIndex + 1));
                    break;
                case Keys.Enter or Keys.Space when _hotIndex >= 0:
                    Picked?.Invoke(_hotIndex);
                    break;
            }
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
                _selectedFont.Dispose();
            base.Dispose(disposing);
        }

        private Rectangle RowBounds(int index) => new(0, EdgePadding + index * _rowHeight, Width, _rowHeight);

        private int IndexAt(Point point)
        {
            var index = (point.Y - EdgePadding) / _rowHeight;
            return point.Y >= EdgePadding && index < _items.Count ? index : -1;
        }

        private void SetHot(int index)
        {
            if (index < 0 || index == _hotIndex)
                return;

            _hotIndex = index;
            Invalidate();
        }
    }
}
