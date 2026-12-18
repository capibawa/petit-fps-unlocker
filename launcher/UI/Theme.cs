using System.Drawing.Drawing2D;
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
        ToolStripManager.Renderer = MenuStyle.CreateRenderer();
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

    /// <summary>A pop-up's border, along the inside of its rounded clip filling <paramref name="bounds"/>.</summary>
    public static void DrawPopupBorder(Graphics graphics, RectangleF bounds, float radius) =>
        DrawRoundedBox(graphics, BorderBounds(bounds), Color.Transparent, Border, radius);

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
}
