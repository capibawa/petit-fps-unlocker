namespace PetitFpsUnlocker.UI;

/// <summary>
/// A single-line label whose text starts at its left edge. A plain <see cref="Label"/> pads its text by about
/// a sixth of the font height, which leaves it visibly indented from the boxes and buttons above and below it.
/// </summary>
internal sealed class FlushLabel : Label
{
    private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public FlushLabel() => AutoSize = true;

    public override Size GetPreferredSize(Size proposedSize) =>
        TextRenderer.MeasureText(Text, Font, Size.Empty, Flags) + Padding.Size;

    protected override void OnPaint(PaintEventArgs e) =>
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : SystemColors.GrayText, Flags);
}
