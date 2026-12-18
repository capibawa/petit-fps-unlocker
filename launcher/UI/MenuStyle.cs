using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

/// <summary>Menus and drop-downs in the theme: rounded, unshadowed and fading, with even room around their text.</summary>
internal static class MenuStyle
{
    /// <summary>A menu's drop-down with rounded corners and no shadow, fading in and out if <paramref name="animate"/>.</summary>
    public static void Apply(ToolStripDropDown dropDown, bool animate = true)
    {
        dropDown.DropShadowEnabled = false;
        // Menus otherwise take Windows' menu font.
        dropDown.Font = Control.DefaultFont;
        var smooth = new SmoothPopup(dropDown, Radius);
        if (dropDown is ToolStripDropDownMenu menu)
            menu.Opening += (_, _) => FitToText(menu);
        if (animate)
            AnimateOpenAndClose(dropDown, smooth);
    }

    // As wide as its longest item, with even room either side: menus otherwise keep room for shortcuts and arrows.
    private static void FitToText(ToolStripDropDownMenu menu)
    {
        var widest = menu.Items.OfType<ToolStripMenuItem>()
            .Max(item => TextRenderer.MeasureText(item.Text, item.Font, Size.Empty, TextFormatFlags.NoPadding).Width);
        // Rows as tall as a drop-down list's. The menu ignores its padding, so the end rows' margins leave room inside
        // its border.
        foreach (var item in menu.Items.OfType<ToolStripMenuItem>())
        {
            item.AutoSize = false;
            item.Height = RowHeight(item.Font);
        }
        // With room between its line and a highlighted row.
        foreach (var separator in menu.Items.OfType<ToolStripSeparator>())
        {
            separator.AutoSize = false;
            separator.Height = Ui.Px(9);
        }
        var room = Math.Max(0, HighlightInset - menu.Padding.Top);
        menu.Items[0].Margin = menu.Items[0].Margin with { Top = room };
        menu.Items[^1].Margin = menu.Items[^1].Margin with { Bottom = room };
        menu.AutoSize = true;
        var height = menu.GetPreferredSize(Size.Empty).Height;
        menu.AutoSize = false;
        var checks = menu.Items.OfType<ToolStripMenuItem>().Any(item => item.Checked) ? CheckSize + TextInset : 0;
        menu.Size = new Size(widest + 2 * TextInset + checks, height);
        // Its items paint only within themselves, so they span it for their highlight.
        foreach (ToolStripItem item in menu.Items)
            item.Width = menu.Width;
    }

    /// <summary>The width of the tick that marks the chosen row of a menu or drop-down list.</summary>
    public static int CheckSize => Ui.Px(10);

    /// <summary>The tick marking a menu or list's chosen row, ending at <paramref name="right"/>.</summary>
    public static void DrawCheck(Graphics graphics, float right, float centerY)
    {
        float size = CheckSize;
        var box = new RectangleF(right - size, centerY - size / 2, size, size);
        Theme.DrawStroke(graphics, Theme.Text,
            new PointF(box.X + box.Width * 0.1f, box.Y + box.Height * 0.55f),
            new PointF(box.X + box.Width * 0.38f, box.Y + box.Height * 0.8f),
            new PointF(box.X + box.Width * 0.9f, box.Y + box.Height * 0.2f));
    }

    /// <summary>A menu bar's item in the app's font, with even room either side of its text.</summary>
    public static void StyleBarItem(ToolStripMenuItem item)
    {
        item.Font = Control.DefaultFont;
        var height = item.GetPreferredSize(Size.Empty).Height;
        item.AutoSize = false;
        item.Size = new Size(
            TextRenderer.MeasureText(item.Text, item.Font, Size.Empty, TextFormatFlags.NoPadding).Width + 2 * BarTextInset,
            height);
    }

    /// <summary>The height of a row in a menu or drop-down list.</summary>
    public static int RowHeight(Font font) =>
        TextRenderer.MeasureText("Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height + Ui.Px(8);

    /// <summary>The room around a menu's rows, inside its border.</summary>
    public static int Edge => Ui.Px(3);

    /// <summary>How far in from a drop-down menu's edge its text starts.</summary>
    public static int TextInset => Ui.Px(12);

    /// <summary>How far in from a menu bar item's edge its text starts: as far into its highlight as in a drop-down.</summary>
    public static int BarTextInset => BarHighlightInset + TextInset - HighlightInset;

    // Where a highlight starts, in from a drop-down's edge or a menu bar item's.
    private static int HighlightInset => 1 + Edge;
    private static int BarHighlightInset => Ui.Px(3);

    // Fades in as it slides 4px away from where it opens, and fades out.
    private static void AnimateOpenAndClose(ToolStripDropDown dropDown, SmoothPopup smooth)
    {
        var home = Point.Empty;
        var slide = 0;
        var enter = new Transition(dropDown, 150, shown =>
        {
            smooth.Opacity = shown;
            dropDown.Location = home with { Y = home.Y + (int)Math.Round(slide * (1 - shown)) };
        });

        var closing = false;
        var reason = ToolStripDropDownCloseReason.CloseCalled;
        var exit = new Transition(dropDown, 100, gone =>
        {
            smooth.Opacity = 1 - gone;
            if (gone < 1 || !dropDown.Visible)
                return;

            closing = true;
            dropDown.Close(reason);
            closing = false;
        });

        dropDown.Opening += (_, _) =>
        {
            exit.Jump(false);
            // So it doesn't flash in whole before fading in.
            if (NativeMethods.AnimationsEnabled)
                smooth.Opacity = 0;
        };
        dropDown.Opened += (_, _) =>
        {
            home = dropDown.Location;
            slide = OpensUpward(dropDown) ? Ui.Px(4) : -Ui.Px(4);
            enter.Replay();
        };
        // Held open while it fades. A click elsewhere closes it at once, as held open it would keep the mouse from what
        // that click opens.
        dropDown.Closing += (_, e) =>
        {
            if (closing || e.Cancel || !NativeMethods.AnimationsEnabled ||
                e.CloseReason is ToolStripDropDownCloseReason.AppClicked or ToolStripDropDownCloseReason.AppFocusChange)
                return;

            e.Cancel = true;
            reason = e.CloseReason;
            enter.Jump(true);
            exit.Set(true);
        };
    }

    // Opened upward, as a list that doesn't fit below its box does: it then sits just above the mouse.
    private static bool OpensUpward(ToolStripDropDown dropDown)
    {
        var cursor = Cursor.Position;
        var bounds = dropDown.Bounds;
        return cursor.Y >= bounds.Bottom - Ui.Px(4) && cursor.Y <= bounds.Bottom + Ui.Px(48) &&
            cursor.X >= bounds.Left - Ui.Px(4) && cursor.X <= bounds.Right + Ui.Px(4);
    }

    /// <summary>The rounded border of a menu's drop-down filling <paramref name="bounds"/>.</summary>
    public static void DrawBorder(Graphics graphics, RectangleF bounds) => Theme.DrawPopupBorder(graphics, bounds, Radius);

    private static float Radius => Ui.Px(Theme.Radius);

    /// <summary>Draws every menu in the theme, as the app's <see cref="ToolStripManager.Renderer"/>.</summary>
    public static ToolStripRenderer CreateRenderer() => new MenuRenderer();

    /// <summary>Menus in the theme's colours, with rounded highlights.</summary>
    private sealed class MenuRenderer() : ToolStripProfessionalRenderer(new MenuColors())
    {
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Theme.Text : Theme.Muted;

            // Centred in the row like a drop-down list's: the menu's own layout sets text high.
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                (e.TextFormat & TextFormatFlags.HidePrefix);
            var left = e.ToolStrip is ToolStripDropDownMenu ? TextInset - e.Item.Bounds.X : BarTextInset;
            var row = new Rectangle(left, 0, e.Item.Width, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, row, e.TextColor, flags);

            // Drawn here, as a menu without an image column has nowhere for its own.
            if (e.ToolStrip is ToolStripDropDownMenu && e.Item is ToolStripMenuItem { Checked: true })
                DrawCheck(e.Graphics, e.ToolStrip.Width - TextInset - e.Item.Bounds.X, e.Item.Height / 2f);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown dropDown)
                DrawBorder(e.Graphics, new RectangleF(0, 0, dropDown.Width, dropDown.Height));
            else
                base.OnRenderToolStripBorder(e);
        }

        protected override void OnRenderSeparator(ToolStripSeparatorRenderEventArgs e)
        {
            if (e.ToolStrip is not ToolStripDropDownMenu)
            {
                base.OnRenderSeparator(e);
                return;
            }

            using var pen = new Pen(Theme.Border);
            var y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, TextInset - e.Item.Bounds.X, y, e.ToolStrip.Width - TextInset - e.Item.Bounds.X, y);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed)
                return;

            // In a drop-down, across the menu, which can be narrower than its items.
            if (e.ToolStrip is ToolStripDropDownMenu)
            {
                Theme.FillHighlight(e.Graphics, new RectangleF(HighlightInset - e.Item.Bounds.X, 0,
                    e.ToolStrip.Width - 2 * HighlightInset, e.Item.Height));
            }
            else
            {
                Theme.FillHighlight(e.Graphics, new RectangleF(BarHighlightInset, 1, e.Item.Width - 2 * BarHighlightInset, e.Item.Height - 2));
            }
        }
    }

    private sealed class MenuColors : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => Theme.Background;
        public override Color MenuStripGradientEnd => Theme.Background;
        public override Color ToolStripDropDownBackground => Theme.Surface;
        public override Color ImageMarginGradientBegin => Theme.Surface;
        public override Color ImageMarginGradientMiddle => Theme.Surface;
        public override Color ImageMarginGradientEnd => Theme.Surface;
        public override Color MenuBorder => Theme.Border;
        public override Color SeparatorDark => Theme.Border;
        public override Color SeparatorLight => Theme.Surface;
    }
}
