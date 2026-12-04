namespace PetitFpsUnlocker.UI;

/// <summary>
/// A light theme on the Windows 11 UI font, with one accent colour for primary actions and the selected
/// preset: the icon's planet blue, darkened so white text on it stays readable.
/// </summary>
internal static class Theme
{
    public static readonly Color Accent = Color.FromArgb(15, 112, 179);
    public static readonly Color AccentHover = Color.FromArgb(16, 124, 198);
    public static readonly Color AccentPressed = Color.FromArgb(13, 97, 156);

    public static readonly Color Muted = Color.FromArgb(107, 114, 128);
    public static readonly Color Success = Color.FromArgb(21, 128, 61);
    public static readonly Color Error = Color.FromArgb(185, 28, 28);

    public static readonly Color Surface = Color.White;
    public static readonly Color Border = Color.FromArgb(209, 213, 219);
    private static readonly Color SurfaceHover = Color.FromArgb(227, 242, 253);

    /// <summary>Must run before the first window is created.</summary>
    public static void Apply() => Application.SetDefaultFont(PreferredFont());

    /// <summary>
    /// A filled accent button for the main action of a window. While disabled it is outlined instead, since grey
    /// text on the accent fill would be hard to read and still look clickable.
    /// </summary>
    public static T AsPrimary<T>(this T button) where T : ButtonBase
    {
        StylePrimary(button);
        button.EnabledChanged += (_, _) => StylePrimary(button);
        return Sized(button);
    }

    /// <summary>An outlined button for every other action, the same size as <see cref="AsPrimary"/>.</summary>
    public static T AsSecondary<T>(this T button) where T : ButtonBase
    {
        Outlined(button);
        return Sized(button);
    }

    /// <summary>A toggle button for picking one of a few presets: filled when selected, outlined otherwise.</summary>
    public static void StyleChip(ButtonBase chip, bool selected)
    {
        if (selected)
            Filled(chip);
        else
            Outlined(chip);
    }

    // Action buttons share a minimum width, so OK and Cancel come out the same size.
    private static T Sized<T>(T button) where T : ButtonBase
    {
        button.Padding = new Padding(Ui.Px(8), Ui.Px(2), Ui.Px(8), Ui.Px(2));
        button.MinimumSize = new Size(Ui.Px(80), 0);
        return button;
    }

    private static void StylePrimary(ButtonBase button)
    {
        if (button.Enabled)
            Filled(button);
        else
            Outlined(button);
    }

    // Both keep a 1px border, in the fill colour when filled, so switching between them never changes a button's size.
    private static void Filled(ButtonBase button) =>
        Flat(button, back: Accent, border: Accent, hover: AccentHover, pressed: AccentPressed, text: Color.White);

    private static void Outlined(ButtonBase button) =>
        Flat(button, back: Surface, border: Border, hover: SurfaceHover, pressed: SurfaceHover, text: SystemColors.ControlText);

    private static void Flat(ButtonBase button, Color back, Color border, Color hover, Color pressed, Color text)
    {
        button.FlatStyle = FlatStyle.Flat;
        button.FlatAppearance.BorderSize = 1;
        button.FlatAppearance.BorderColor = border;
        button.FlatAppearance.MouseOverBackColor = hover;
        button.FlatAppearance.MouseDownBackColor = pressed;
        button.BackColor = back;
        button.ForeColor = text;
    }

    // Segoe UI Variable is the Windows 11 UI font; Windows 10 falls back to Segoe UI.
    private static Font PreferredFont()
    {
        using var variable = new Font("Segoe UI Variable Text", 9f);
        return variable.Name == "Segoe UI Variable Text" ? new Font(variable, FontStyle.Regular) : new Font("Segoe UI", 9f);
    }
}
