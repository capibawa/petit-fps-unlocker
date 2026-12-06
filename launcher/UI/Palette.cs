using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

/// <summary>The colours of a <see cref="ColorTheme"/>. Surface, success and error are shared by every theme.</summary>
internal sealed record Palette(
    Color Background,
    // Faded towards the background, so a disabled control can't pass for a hovered one.
    Color DisabledSurface,
    Color Border,
    Color BorderHover,
    // An off switch's track, hovered.
    Color TrackHover,
    // Tinted like the background, leaving the accent to mean selected or primary.
    Color SurfaceHover,
    Color SurfacePressed,
    Color Text,
    Color Muted,
    Color Accent,
    Color AccentHover,
    Color AccentPressed,
    // Deeper, for a window's main action, so it doesn't look like a selected preset.
    Color Primary,
    Color PrimaryHover,
    Color PrimaryPressed,
    Color AccentStrong,
    Color AccentText,
    Color Idle)
{
    public static readonly Color Surface = Hex("FFFFFF");
    public static readonly Color Success = Hex("5FBF85");
    public static readonly Color Error = Hex("E9808B");

    // Each row: background, disabled, borders, track and surface states; text and muted; accents; idle.
    public static readonly Palette Cream = new(
        Hex("FFFCF7"), Hex("FBF9F5"), Hex("ECE3D6"), Hex("D4CCC1"), Hex("E0D8CB"), Hex("F6F2ED"), Hex("EEE5D9"),
        Hex("4A3F35"), Hex("7A6957"),
        Hex("A9CDF2"), Hex("BBD8F5"), Hex("96C0EC"), Hex("8DBBEA"), Hex("9DC5EE"), Hex("7DB0E4"), Hex("5B93CC"), Hex("24405F"),
        Hex("C9B8A3"));

    public static readonly Palette Lavender = new(
        Hex("FBF9FE"), Hex("F8F6FB"), Hex("E8E3F3"), Hex("D3CCE3"), Hex("DED8EC"), Hex("F4F1FA"), Hex("EAE5F4"),
        Hex("3F3950"), Hex("6F6882"),
        Hex("D6CCF8"), Hex("E0D8FA"), Hex("C9BCF4"), Hex("BCADF3"), Hex("C8BBF5"), Hex("AE9DEF"), Hex("8170CF"), Hex("2F2558"),
        Hex("C3BBD3"));

    public static readonly Palette Peach = new(
        Hex("FFF9F4"), Hex("FCF7F2"), Hex("F1E2D6"), Hex("DCCBBE"), Hex("E8D7C9"), Hex("FCF3EC"), Hex("F5E6DA"),
        Hex("4D3B31"), Hex("816658"),
        Hex("FFD6BE"), Hex("FFE0CD"), Hex("FCC9AB"), Hex("FBAC7D"), Hex("FCB88F"), Hex("F89E6C"), Hex("D4753A"), Hex("5E2C12"),
        Hex("D3BFAF"));

    public static readonly Palette Mint = new(
        Hex("F6FBF8"), Hex("F3F8F5"), Hex("DCEBE3"), Hex("C3D8CD"), Hex("CFE2D8"), Hex("EEF6F2"), Hex("E0EEE7"),
        Hex("2F433C"), Hex("5B7068"),
        Hex("C2E8D6"), Hex("CFEDDF"), Hex("B2E0CB"), Hex("80CEAD"), Hex("8ED4B6"), Hex("71C6A2"), Hex("46A07E"), Hex("1C4536"),
        Hex("B5C9BF"));

    public static readonly Palette Strawberry = new(
        Hex("FFF8F9"), Hex("FCF5F6"), Hex("F2E0E4"), Hex("DDC8CD"), Hex("E9D4D9"), Hex("FCF0F2"), Hex("F5E2E6"),
        Hex("4B3A3F"), Hex("7A666F"),
        Hex("F8CFD9"), Hex("FADAE2"), Hex("F5C1CE"), Hex("F1ABBE"), Hex("F4B8C7"), Hex("ED9CB2"), Hex("CF6F8A"), Hex("5B2333"),
        Hex("D6BFC5"));

    public static Palette For(ColorTheme theme) => theme switch
    {
        ColorTheme.Lavender => Lavender,
        ColorTheme.Peach => Peach,
        ColorTheme.Mint => Mint,
        ColorTheme.Strawberry => Strawberry,
        _ => Cream,
    };

    /// <summary>Every colour, in the same order for any palette.</summary>
    public Color[] All =>
    [
        Background, DisabledSurface, Border, BorderHover, TrackHover, SurfaceHover, SurfacePressed, Text, Muted,
        Accent, AccentHover, AccentPressed, Primary, PrimaryHover, PrimaryPressed, AccentStrong, AccentText, Idle,
    ];

    private static Color Hex(string rgb) => Color.FromArgb(unchecked((int)(0xFF000000 | Convert.ToUInt32(rgb, 16))));
}
