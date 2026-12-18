using System.Drawing.Imaging;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

internal static class ToolTipStyle
{
    private static float Radius => Ui.Px(Theme.SmallRadius);

    /// <summary>Draws <paramref name="tips"/> in the theme's colours and font, rounded and without a shadow.</summary>
    public static void Apply(ToolTip tips)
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
                graphics.Clear(Theme.Surface);
                Theme.DrawPopupBorder(graphics, new RectangleF(0, 0, content.Width, content.Height), Radius);
                var text = Rectangle.Inflate(new Rectangle(Point.Empty, content.Size), -padding.Width - 1, -padding.Height - 1);
                // Given its background, which ClearType blends with.
                TextRenderer.DrawText(graphics, e.ToolTipText, Control.DefaultFont, text, Theme.Text, Theme.Surface, Flags(e.ToolTipText));
            }

            var hdc = e.Graphics.GetHdc();
            var tip = NativeMethods.WindowFromDC(hdc);
            e.Graphics.ReleaseHdc(hdc);
            SmoothPopup.Show(tip, content, Radius);
        };
    }
}
