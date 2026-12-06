using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

/// <summary>A soft pastel theme: cream windows, pastel blue accents, rounded corners and the bundled Nunito font.</summary>
internal static class Theme
{
    public static readonly Color Background = ColorTranslator.FromHtml("#FFFCF7");
    public static readonly Color Surface = ColorTranslator.FromHtml("#FFFFFF");
    // Faded towards the background, so a disabled control can't pass for a hovered one.
    public static readonly Color DisabledSurface = ColorTranslator.FromHtml("#FBF9F5");
    public static readonly Color Border = ColorTranslator.FromHtml("#ECE3D6");
    public static readonly Color BorderHover = ColorTranslator.FromHtml("#D4CCC1");
    // An off switch's track, hovered.
    public static readonly Color TrackHover = ColorTranslator.FromHtml("#E0D8CB");
    // Warm, leaving blue to mean selected or primary.
    public static readonly Color SurfaceHover = ColorTranslator.FromHtml("#F6F2ED");
    public static readonly Color SurfacePressed = ColorTranslator.FromHtml("#EEE5D9");

    public static readonly Color Text = ColorTranslator.FromHtml("#4A3F35");
    public static readonly Color Muted = ColorTranslator.FromHtml("#7A6957");

    public static readonly Color Accent = ColorTranslator.FromHtml("#A9CDF2");
    public static readonly Color AccentHover = ColorTranslator.FromHtml("#BBD8F5");
    public static readonly Color AccentPressed = ColorTranslator.FromHtml("#96C0EC");
    // A deeper blue for a window's main action, so it doesn't look like a selected preset.
    public static readonly Color Primary = ColorTranslator.FromHtml("#8DBBEA");
    public static readonly Color PrimaryHover = ColorTranslator.FromHtml("#9DC5EE");
    public static readonly Color PrimaryPressed = ColorTranslator.FromHtml("#7DB0E4");
    public static readonly Color AccentStrong = ColorTranslator.FromHtml("#5B93CC");
    public static readonly Color AccentText = ColorTranslator.FromHtml("#24405F");

    // Status dots.
    public static readonly Color Success = ColorTranslator.FromHtml("#5FBF85");
    public static readonly Color Error = ColorTranslator.FromHtml("#E9808B");
    public static readonly Color Idle = ColorTranslator.FromHtml("#C9B8A3");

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

    /// <summary>Cream background and title bar, and rounded corners on Windows 11.</summary>
    public static void StyleWindow(Form form)
    {
        form.BackColor = Background;
        form.ForeColor = Text;
        form.HandleCreated += (_, _) =>
        {
            SetWindowAttribute(form.Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, NativeMethods.DWMWCP_ROUND);
            SetWindowAttribute(form.Handle, NativeMethods.DWMWA_CAPTION_COLOR, ColorTranslator.ToWin32(Background));
            SetWindowAttribute(form.Handle, NativeMethods.DWMWA_TEXT_COLOR, ColorTranslator.ToWin32(Text));
            SetWindowAttribute(form.Handle, NativeMethods.DWMWA_BORDER_COLOR, ColorTranslator.ToWin32(Border));
        };
    }

    /// <summary>
    /// A menu's drop-down without a shadow, fading in and out if <paramref name="animate"/>. Its corners stay square:
    /// Windows 11 gives rounded pop-ups a shadow that can't be turned off.
    /// </summary>
    public static void Style(ToolStripDropDown dropDown, bool animate = true)
    {
        dropDown.DropShadowEnabled = false;
        dropDown.HandleCreated += (_, _) =>
            SetWindowAttribute(dropDown.Handle, NativeMethods.DWMWA_WINDOW_CORNER_PREFERENCE, NativeMethods.DWMWCP_DONOTROUND);
        if (animate)
            AnimateOpenAndClose(dropDown);
    }

    // Fades in as it slides 4px away from where it opens, and fades out.
    private static void AnimateOpenAndClose(ToolStripDropDown dropDown)
    {
        var home = Point.Empty;
        var slide = 0;
        var enter = new Transition(dropDown, 150, shown =>
        {
            dropDown.Opacity = shown;
            dropDown.Location = home with { Y = home.Y + (int)Math.Round(slide * (1 - shown)) };
        });

        var closing = false;
        var reason = ToolStripDropDownCloseReason.CloseCalled;
        var exit = new Transition(dropDown, 100, gone =>
        {
            dropDown.Opacity = 1 - gone;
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
                dropDown.Opacity = 0;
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

    /// <summary>Draws <paramref name="tips"/> in the theme's colours and font, without a shadow.</summary>
    public static void Style(ToolTip tips)
    {
        const TextFormatFlags flags = TextFormatFlags.NoPrefix | TextFormatFlags.WordBreak;
        var padding = new Size(Ui.Px(8), Ui.Px(5));
        var maxWidth = Ui.Px(320);

        tips.OwnerDraw = true;
        tips.Popup += (_, e) =>
        {
            NativeMethods.RemoveDropShadow("tooltips_class32");
            var text = tips.GetToolTip(e.AssociatedControl);
            var size = TextRenderer.MeasureText(text, Control.DefaultFont, new Size(maxWidth, 0), flags);
            e.ToolTipSize = size + padding + padding + new Size(2, 2);
        };
        tips.Draw += (_, e) =>
        {
            using (var fill = new SolidBrush(Surface))
                e.Graphics.FillRectangle(fill, e.Bounds);
            using (var pen = new Pen(Border))
                e.Graphics.DrawRectangle(pen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);

            var text = Rectangle.Inflate(e.Bounds, -padding.Width - 1, -padding.Height - 1);
            TextRenderer.DrawText(e.Graphics, e.ToolTipText, Control.DefaultFont, text, Text, flags);
        };
    }

    /// <summary>A filled button for the main action of a window, outlined instead while disabled.</summary>
    public static RoundedButton AsPrimary(this RoundedButton button)
    {
        StylePrimary(button);
        button.EnabledChanged += (_, _) => StylePrimary(button);
        return Sized(button);
    }

    /// <summary>An outlined button for every other action, the same size as <see cref="AsPrimary"/>.</summary>
    public static RoundedButton AsSecondary(this RoundedButton button)
    {
        Outlined(button);
        return Sized(button);
    }

    /// <summary>An outlined chip; its <see cref="ChipRow"/> draws the selection over it.</summary>
    public static RoundedButton AsChip(this RoundedButton chip)
    {
        Outlined(chip);
        return chip;
    }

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
        DrawRoundedBox(graphics, new RectangleF(0.5f, 0.5f, control.Width - 1.5f, control.Height - 1.5f), fill, border, radius);
    }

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

    /// <summary>A 2px rounded line, for chevrons and check marks.</summary>
    public static void DrawStroke(Graphics graphics, Color color, params PointF[] points)
    {
        using var pen = new Pen(color, Ui.Px(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round };

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.DrawLines(pen, points);
        graphics.SmoothingMode = SmoothingMode.Default;
    }

    // A shared minimum size, so OK and Cancel come out the same.
    private static RoundedButton Sized(RoundedButton button)
    {
        button.Padding = new Padding(Ui.Px(10), Ui.Px(3), Ui.Px(10), Ui.Px(3));
        button.MinimumSize = new Size(Ui.Px(84), Ui.Px(32));
        return button;
    }

    private static void StylePrimary(RoundedButton button)
    {
        if (button.Enabled)
            button.SetColors(fill: Primary, hover: PrimaryHover, pressed: PrimaryPressed, text: AccentText);
        else
            Outlined(button);
    }

    private static void Outlined(RoundedButton button) => button.SetColors(
        fill: Surface, hover: SurfaceHover, pressed: SurfacePressed, text: Text, border: (Border, BorderHover));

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
            base.OnRenderItemText(e);
        }

        protected override void OnRenderMenuItemBackground(ToolStripItemRenderEventArgs e)
        {
            if (e.Item.Selected || e.Item.Pressed)
                FillHighlight(e.Graphics, new RectangleF(Ui.Px(2), 1, e.Item.Width - Ui.Px(4), e.Item.Height - 2));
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
