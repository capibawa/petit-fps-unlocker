using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using PetitFpsUnlocker.Interop;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

/// <summary>A soft pastel theme in one of several palettes, with rounded corners and the bundled Nunito font.</summary>
internal static class Theme
{
    /// <summary>The colours in use, which <see cref="SetPalette"/> changes.</summary>
    public static Palette Palette { get; private set; } = Palette.Cream;

    public static Color Background => Palette.Background;
    public static Color DisabledSurface => Palette.DisabledSurface;
    public static Color Border => Palette.Border;
    public static Color BorderHover => Palette.BorderHover;
    public static Color TrackHover => Palette.TrackHover;
    public static Color SurfaceHover => Palette.SurfaceHover;
    public static Color SurfacePressed => Palette.SurfacePressed;
    public static Color Text => Palette.Text;
    public static Color Muted => Palette.Muted;
    public static Color Accent => Palette.Accent;
    public static Color AccentHover => Palette.AccentHover;
    public static Color AccentPressed => Palette.AccentPressed;
    public static Color AccentStrong => Palette.AccentStrong;
    public static Color AccentText => Palette.AccentText;
    public static Color Idle => Palette.Idle;
    public static Color Surface => Palette.Surface;
    public static Color Success => Palette.Success;
    public static Color Error => Palette.Error;

    // Corner radii at 96 DPI.
    public const int Radius = 10;
    public const int SmallRadius = 5;

    // Kept for the life of the app: fonts added to it are read from memory it doesn't own.
    private static readonly PrivateFontCollection BundledFonts = new();

    public static FontFamily FontFamily { get; private set; } = SystemFonts.MessageBoxFont!.FontFamily;

    /// <summary>
    /// The default font in semibold, for buttons, headings and names. Bold is kept for large text, where it doesn't look
    /// heavy.
    /// </summary>
    public static Font SemiBoldFont { get; private set; } = SystemFonts.MessageBoxFont!;

    /// <summary>A smaller font, for descriptions under a setting.</summary>
    public static Font SmallFont { get; private set; } = SystemFonts.MessageBoxFont!;

    /// <summary>Must run before the first window is created.</summary>
    public static void Apply()
    {
        LoadNunito();
        // The files name their families oddly, but these are Nunito's regular and bold, and its semibold.
        FontFamily = new FontFamily("Nunito ExtraLight", BundledFonts);
        var font = new Font(FontFamily, 10f);
        SemiBoldFont = new Font(new FontFamily("Nunito ExtraLight SemiBold", BundledFonts), 10f);
        SmallFont = new Font(FontFamily, 9f);
        Application.SetDefaultFont(font);
        ToolStripManager.Renderer = new MenuRenderer();
    }

    /// <summary>The background colour on the window and its title bar, and rounded corners on Windows 11.</summary>
    public static void StyleWindow(Form form)
    {
        form.BackColor = Background;
        form.ForeColor = Text;
        form.HandleCreated += (_, _) =>
        {
            SetWindowAttribute(form.Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, NativeMethods.DWMWCP_ROUND);
            StyleTitleBar(form);
        };
    }

    private static void StyleTitleBar(Form form)
    {
        SetWindowAttribute(form.Handle, NativeMethods.DWMWA_CAPTION_COLOR, ColorTranslator.ToWin32(Background));
        SetWindowAttribute(form.Handle, NativeMethods.DWMWA_TEXT_COLOR, ColorTranslator.ToWin32(Text));
        SetWindowAttribute(form.Handle, NativeMethods.DWMWA_BORDER_COLOR, ColorTranslator.ToWin32(Border));
    }

    /// <summary>Switches to <paramref name="theme"/>'s palette, re-colouring the open windows.</summary>
    public static void SetPalette(ColorTheme theme)
    {
        var old = Palette;
        Palette = Palette.For(theme);
        if (Palette == old)
            return;

        // Colours given to controls once are swapped for the new palette's; everything else reads it as it paints.
        // Shared colours stay put, even where a palette reuses one (Cream's accent text is the surface's white).
        var shared = new[] { Palette.Surface, Palette.Success, Palette.Error }.Select(color => color.ToArgb()).ToHashSet();
        var swaps = old.All.Zip(Palette.All)
            .Where(pair => !shared.Contains(pair.First.ToArgb()))
            .DistinctBy(pair => pair.First.ToArgb())
            .ToDictionary(pair => pair.First.ToArgb(), pair => pair.Second);
        Color Swap(Color color) => swaps.GetValueOrDefault(color.ToArgb(), color);
        foreach (var form in Application.OpenForms.Cast<Form>().ToList())
        {
            // Read first, as a control that inherits its parent's colours changes along with it.
            var controls = Descendants(form).Prepend(form).Select(control => (control, control.BackColor, control.ForeColor)).ToList();
            foreach (var (control, back, fore) in controls)
            {
                if (Swap(back) != back)
                    control.BackColor = Swap(back);
                if (Swap(fore) != fore)
                    control.ForeColor = Swap(fore);
            }
            if (form.IsHandleCreated)
                StyleTitleBar(form);
            form.Invalidate(invalidateChildren: true);
        }
    }

    private static IEnumerable<Control> Descendants(Control parent) =>
        parent.Controls.Cast<Control>().SelectMany(child => Descendants(child).Prepend(child));

    /// <summary>A menu's drop-down with rounded corners and no shadow, fading in and out if <paramref name="animate"/>.</summary>
    public static void Style(ToolStripDropDown dropDown, bool animate = true)
    {
        dropDown.DropShadowEnabled = false;
        // Menus otherwise take Windows' menu font.
        dropDown.Font = Control.DefaultFont;
        var smooth = new SmoothPopup(dropDown, MenuRadius);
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
            item.Height = MenuRowHeight(item.Font);
        }
        // With room between its line and a highlighted row.
        foreach (var separator in menu.Items.OfType<ToolStripSeparator>())
        {
            separator.AutoSize = false;
            separator.Height = Ui.Px(9);
        }
        var room = Math.Max(0, MenuHighlightInset - menu.Padding.Top);
        menu.Items[0].Margin = menu.Items[0].Margin with { Top = room };
        menu.Items[^1].Margin = menu.Items[^1].Margin with { Bottom = room };
        menu.AutoSize = true;
        var height = menu.GetPreferredSize(Size.Empty).Height;
        menu.AutoSize = false;
        var checks = menu.Items.OfType<ToolStripMenuItem>().Any(item => item.Checked) ? CheckSize + MenuTextInset : 0;
        menu.Size = new Size(widest + 2 * MenuTextInset + checks, height);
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
        DrawStroke(graphics, Text,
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
    public static int MenuRowHeight(Font font) =>
        TextRenderer.MeasureText("Ag", font, Size.Empty, TextFormatFlags.NoPadding).Height + Ui.Px(8);

    /// <summary>The room around a menu's rows, inside its border.</summary>
    public static int MenuEdge => Ui.Px(3);

    /// <summary>How far in from a drop-down menu's edge its text starts.</summary>
    public static int MenuTextInset => Ui.Px(12);

    /// <summary>How far in from a menu bar item's edge its text starts: as far into its highlight as in a drop-down.</summary>
    public static int BarTextInset => BarHighlightInset + MenuTextInset - MenuHighlightInset;

    // Where a highlight starts, in from a drop-down's edge or a menu bar item's.
    private static int MenuHighlightInset => 1 + MenuEdge;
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

    /// <summary>Draws <paramref name="tips"/> in the theme's colours and font, rounded and without a shadow.</summary>
    public static void Style(ToolTip tips)
    {
        // Sentences wrap; a path stays on one line, as it would break mid-name.
        static TextFormatFlags Flags(string? text) =>
            TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | (Path.IsPathFullyQualified(text ?? "") ? TextFormatFlags.SingleLine : TextFormatFlags.WordBreak);
        var padding = new Size(Ui.Px(10), Ui.Px(5));
        var maxWidth = Ui.Px(320);

        tips.OwnerDraw = true;
        // Windows' own fade would replace SmoothPopup's image.
        tips.UseFading = tips.UseAnimation = false;
        tips.Popup += (_, e) =>
        {
            NativeMethods.RemoveDropShadow("tooltips_class32");
            var text = tips.GetToolTip(e.AssociatedControl);
            var size = TextRenderer.MeasureText(text, Control.DefaultFont, new Size(maxWidth, 0), Flags(text));
            e.ToolTipSize = size + padding + padding + new Size(2, 2);
        };
        tips.Draw += (_, e) =>
        {
            using var content = new Bitmap(e.Bounds.Width, e.Bounds.Height, PixelFormat.Format32bppRgb);
            using (var graphics = Graphics.FromImage(content))
            {
                graphics.Clear(Surface);
                DrawPopupBorder(graphics, new RectangleF(0, 0, content.Width, content.Height), TipRadius);
                var text = Rectangle.Inflate(new Rectangle(Point.Empty, content.Size), -padding.Width - 1, -padding.Height - 1);
                // Given its background, which ClearType blends with.
                TextRenderer.DrawText(graphics, e.ToolTipText, Control.DefaultFont, text, Text, Surface, Flags(e.ToolTipText));
            }

            var hdc = e.Graphics.GetHdc();
            var tip = NativeMethods.WindowFromDC(hdc);
            e.Graphics.ReleaseHdc(hdc);
            SmoothPopup.Show(tip, content, TipRadius);
        };
    }

    /// <summary>A filled button for the main action of a window.</summary>
    public static RoundedButton AsPrimary(this RoundedButton button)
    {
        button.Primary = true;
        return Sized(button);
    }

    /// <summary>An outlined button for every other action, the same size as <see cref="AsPrimary"/>.</summary>
    public static RoundedButton AsSecondary(this RoundedButton button) => Sized(button);

    public static GraphicsPath RoundedRectangle(RectangleF bounds, float radius)
    {
        var diameter = Math.Min(2 * radius, Math.Min(bounds.Width, bounds.Height));
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Y, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();
        return path;
    }

    /// <summary>
    /// Paints <paramref name="control"/> as a rounded box with a 1px border, filling the corners outside it with
    /// its parent's colour so they blend in.
    /// </summary>
    public static void PaintRoundedBox(Graphics graphics, Control control, Color fill, Color border, float radius)
    {
        graphics.Clear(control.Parent?.BackColor ?? Background);
        DrawRoundedBox(graphics, BorderBounds(control.ClientRectangle), fill, border, radius);
    }

    /// <summary>Where to draw a 1px border so it falls on whole pixels just inside <paramref name="bounds"/>.</summary>
    public static RectangleF BorderBounds(RectangleF bounds) =>
        new(bounds.X + 0.5f, bounds.Y + 0.5f, bounds.Width - 1.5f, bounds.Height - 1.5f);

    public static void DrawRoundedBox(Graphics graphics, RectangleF bounds, Color fill, Color border, float radius)
    {
        using var path = RoundedRectangle(bounds, radius);
        using var brush = new SolidBrush(fill);
        using var pen = new Pen(border);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(brush, path);
        graphics.DrawPath(pen, path);
        graphics.SmoothingMode = SmoothingMode.Default;
    }

    /// <summary>The soft rounded highlight behind a hovered menu or list row; partly see-through while it fades.</summary>
    public static void FillHighlight(Graphics graphics, RectangleF bounds, float opacity = 1)
    {
        using var path = RoundedRectangle(bounds, Ui.Px(SmallRadius));
        using var brush = new SolidBrush(Color.FromArgb((int)Math.Round(255 * opacity), SurfaceHover));

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.FillPath(brush, path);
        graphics.SmoothingMode = SmoothingMode.Default;
    }

    /// <summary>The rounded border of a menu's drop-down filling <paramref name="bounds"/>.</summary>
    public static void DrawMenuBorder(Graphics graphics, RectangleF bounds) => DrawPopupBorder(graphics, bounds, MenuRadius);

    // Along the inside of a pop-up's rounded clip.
    private static void DrawPopupBorder(Graphics graphics, RectangleF bounds, float radius) =>
        DrawRoundedBox(graphics, BorderBounds(bounds), Color.Transparent, Border, radius);

    private static float MenuRadius => Ui.Px(Radius);
    private static float TipRadius => Ui.Px(SmallRadius);

    // 1.67px at 96 DPI, but never under 2px, which would blur.
    public static float StrokeWidth => Math.Max(2, Ui.Px(10) / 6f);

    /// <summary>A rounded line, for chevrons and check marks.</summary>
    public static void DrawStroke(Graphics graphics, Color color, params PointF[] points)
    {
        using var pen = new Pen(color, StrokeWidth) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.DrawLines(pen, points);
        graphics.SmoothingMode = SmoothingMode.Default;
    }

    // A shared minimum size, so OK and Cancel come out the same.
    private static RoundedButton Sized(RoundedButton button)
    {
        button.Padding = new Padding(Ui.Px(10), Ui.Px(3), Ui.Px(10), Ui.Px(3));
        button.MinimumSize = new Size(Ui.Px(84), Ui.ControlHeight);
        return button;
    }

    private static void LoadNunito()
    {
        foreach (var name in new[] { "Nunito-Regular.ttf", "Nunito-SemiBold.ttf", "Nunito-Bold.ttf" })
        {
            using var stream = typeof(Theme).Assembly.GetManifestResourceStream(name)!;
            var bytes = new byte[stream.Length];
            stream.ReadExactly(bytes);

            // GDI+ reads the font from here for as long as the app runs, so it is never freed.
            var memory = Marshal.AllocCoTaskMem(bytes.Length);
            Marshal.Copy(bytes, 0, memory, bytes.Length);
            BundledFonts.AddMemoryFont(memory, bytes.Length);

            // Native controls and TextRenderer draw with GDI, which keeps its own list of fonts.
            NativeMethods.AddFontMemResourceEx(memory, (uint)bytes.Length, 0, out _);
        }
    }

    private static void SetWindowAttribute(nint hwnd, uint attribute, int value) =>
        NativeMethods.DwmSetWindowAttribute(hwnd, attribute, value, sizeof(int));

    /// <summary>Menus in the theme's colours, with rounded highlights.</summary>
    private sealed class MenuRenderer() : ToolStripProfessionalRenderer(new MenuColors())
    {
        protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
        {
            e.TextColor = e.Item.Enabled ? Text : Muted;

            // Centred in the row like a drop-down list's: the menu's own layout sets text high.
            var flags = TextFormatFlags.NoPadding | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                (e.TextFormat & TextFormatFlags.HidePrefix);
            var left = e.ToolStrip is ToolStripDropDownMenu ? MenuTextInset - e.Item.Bounds.X : BarTextInset;
            var row = new Rectangle(left, 0, e.Item.Width, e.Item.Height);
            TextRenderer.DrawText(e.Graphics, e.Text, e.TextFont, row, e.TextColor, flags);

            // Drawn here, as a menu without an image column has nowhere for its own.
            if (e.ToolStrip is ToolStripDropDownMenu && e.Item is ToolStripMenuItem { Checked: true })
                DrawCheck(e.Graphics, e.ToolStrip.Width - MenuTextInset - e.Item.Bounds.X, e.Item.Height / 2f);
        }

        protected override void OnRenderToolStripBorder(ToolStripRenderEventArgs e)
        {
            if (e.ToolStrip is ToolStripDropDown dropDown)
                DrawMenuBorder(e.Graphics, new RectangleF(0, 0, dropDown.Width, dropDown.Height));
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

            using var pen = new Pen(Border);
            var y = e.Item.Height / 2;
            e.Graphics.DrawLine(pen, MenuTextInset - e.Item.Bounds.X, y, e.ToolStrip.Width - MenuTextInset - e.Item.Bounds.X, y);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (!e.Item.Selected && !e.Item.Pressed)
                return;

            // In a drop-down, across the menu, which can be narrower than its items.
            if (e.ToolStrip is ToolStripDropDownMenu)
            {
                FillHighlight(e.Graphics, new RectangleF(MenuHighlightInset - e.Item.Bounds.X, 0,
                    e.ToolStrip.Width - 2 * MenuHighlightInset, e.Item.Height));
            }
            else
            {
                FillHighlight(e.Graphics, new RectangleF(BarHighlightInset, 1, e.Item.Width - 2 * BarHighlightInset, e.Item.Height - 2));
            }
        }
    }

    private sealed class MenuColors : ProfessionalColorTable
    {
        public override Color MenuStripGradientBegin => Background;
        public override Color MenuStripGradientEnd => Background;
        public override Color ToolStripDropDownBackground => Surface;
        public override Color ImageMarginGradientBegin => Surface;
        public override Color ImageMarginGradientMiddle => Surface;
        public override Color ImageMarginGradientEnd => Surface;
        public override Color MenuBorder => Border;
        public override Color SeparatorDark => Border;
        public override Color SeparatorLight => Surface;
    }
}
