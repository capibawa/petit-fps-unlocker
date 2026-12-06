namespace PetitFpsUnlocker.UI;

/// <summary>
/// A themed drop-down. Click it, or press Enter, Space, F4 or Alt+Down, to open it; the arrow keys and mouse wheel
/// step through the items.
/// </summary>
internal sealed class ChoiceBox : Control
{
    private const TextFormatFlags TextFlags =
        TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
        TextFormatFlags.NoPadding;

    private readonly IReadOnlyList<string> _items;
    private int _selectedIndex;
    private readonly Transition _hover;
    private readonly Transition _open;
    // The list while it's showing, or fading out.
    private ToolStripDropDown? _menu;
    // When a click on this box last closed its list. The list can close as the mouse goes down, before this box hears
    // of it, so that click arrives next and mustn't reopen it.
    private long? _clickClosedListAt;

    public ChoiceBox(IReadOnlyList<string> items, int selectedIndex)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
        TabStop = true;
        Cursor = Cursors.Hand;
        _hover = new Transition(this);
        _open = new Transition(this);

        _items = items;
        _selectedIndex = selectedIndex;
        Height = RoundedField.HeightFor(Font);
    }

    /// <summary>Raised when the user picks a different item.</summary>
    public event Action<int>? SelectedIndexChanged;

    // Shared with the open list and text fields, so their text lines up.
    private static int TextInset => RoundedField.HorizontalPadding / 2;
    private static int ChevronHalfWidth => Ui.Px(4);
    // Set in by a stroke's width, so its ink sits as far from the edge as the text's, which starts a little past the inset.
    private static int ArrowWidth => 2 * (TextInset + ChevronHalfWidth + (int)MathF.Ceiling(Theme.StrokeWidth));

    protected override void OnPaint(PaintEventArgs e)
    {
        // Hovering tints it and darkens its border; only keyboard focus outlines it.
        var fill = Enabled ? _hover.Between(Theme.Surface, Theme.SurfaceHover) : Theme.DisabledSurface;
        var border = !Enabled ? Theme.Border : Focused && ShowFocusCues ? Theme.AccentStrong : _hover.Between(Theme.Border, Theme.BorderHover);
        Theme.PaintRoundedBox(e.Graphics, this, fill, border, Ui.Px(Theme.Radius));

        var text = new Rectangle(TextInset, 0, Width - TextInset - ArrowWidth, Height);
        TextRenderer.DrawText(e.Graphics, _items[_selectedIndex], Font, text, Enabled ? Theme.Text : Theme.Muted, TextFlags);

        // The chevron turns to point up while the list is open.
        var center = new PointF(Width - ArrowWidth / 2f, Height / 2f);
        var half = ChevronHalfWidth;
        var angle = MathF.PI * _open.Value;
        PointF Turned(float x, float y) => new(
            center.X + x * MathF.Cos(angle) - y * MathF.Sin(angle),
            center.Y + x * MathF.Sin(angle) + y * MathF.Cos(angle));
        Theme.DrawStroke(e.Graphics, Enabled ? Theme.Muted : Theme.Border,
            Turned(-half, -half / 2f), Turned(0, half / 2f), Turned(half, -half / 2f));
    }

    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        // Taken before focusing, which can close it.
        var menu = _menu;
        Focus();
        if (e.Button != MouseButtons.Left)
            return;

        // A click toggles the list, whether it arrives while the list is open or just after the list closed itself.
        var closedList = Environment.TickCount64 - _clickClosedListAt <= 250;
        _clickClosedListAt = null;
        if (menu is not null)
            menu.Close(ToolStripDropDownCloseReason.CloseCalled);
        else if (!closedList)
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
        _hover.Set(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover.Set(false);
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
        // As it starts to close, before it fades out.
        menu.Closing += (_, e) =>
        {
            if (e.CloseReason == ToolStripDropDownCloseReason.AppClicked && ClientRectangle.Contains(PointToClient(Cursor.Position)))
                _clickClosedListAt = Environment.TickCount64;
            _open.Set(false);
        };
        menu.Closed += (_, _) =>
        {
            if (_menu == menu)
                _menu = null;
            BeginInvoke(menu.Dispose);
        };
        _menu = menu;
        // Above the box when it doesn't fit below, rather than over it.
        var gap = Ui.Px(2);
        var height = list.Height + menu.Padding.Vertical;
        var screen = Screen.FromControl(this).WorkingArea;
        var top = PointToScreen(Point.Empty).Y;
        var above = top + Height + gap + height > screen.Bottom && top - gap - height >= screen.Top;
        menu.Show(this, new Point(0, above ? -gap - height : Height + gap));
        _open.Set(true);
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

    /// <summary>The open list, drawn by hand because menu items place their text their own way.</summary>
    private sealed class ChoiceList : Control
    {
        private readonly IReadOnlyList<string> _items;
        private readonly int _selectedIndex;
        private readonly int _rowHeight;
        private int _hotIndex;

        private static int EdgePadding => Theme.MenuEdge;

        public ChoiceList(IReadOnlyList<string> items, int selectedIndex, Font font, int width)
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.Selectable, true);
            _items = items;
            _selectedIndex = _hotIndex = selectedIndex;
            Font = font;
            _rowHeight = Theme.MenuRowHeight(font);
            Size = new Size(width, _rowHeight * items.Count + 2 * EdgePadding);
            Cursor = Cursors.Hand;
        }

        public event Action<int>? Picked;

        protected override void OnPaint(PaintEventArgs e)
        {
            e.Graphics.Clear(Theme.Surface);
            // The drop-down's corners, which this list covers; it sits 1px in.
            Theme.DrawMenuBorder(e.Graphics, new RectangleF(-1, -1, Width + 2, Height + 2));
            for (var index = 0; index < _items.Count; index++)
            {
                var row = RowBounds(index);
                if (index == _hotIndex)
                    Theme.FillHighlight(e.Graphics, Rectangle.Inflate(row, -EdgePadding, 0));

                // The list sits 1px in, inside its border, and the chosen row's tick sits under the box's chevron.
                var check = Width + 1 - ArrowWidth / 2f + Theme.CheckSize / 2f;
                var text = row with { X = TextInset - 1, Width = (int)check - Theme.CheckSize - TextInset };
                TextRenderer.DrawText(e.Graphics, _items[index], Font, text, Theme.Text, TextFlags);
                if (index == _selectedIndex)
                    Theme.DrawCheck(e.Graphics, check, row.Y + row.Height / 2f);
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
