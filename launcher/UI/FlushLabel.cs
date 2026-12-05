namespace PetitFpsUnlocker.UI;

/// <summary>A single-line label without <see cref="Label"/>'s text padding, so it lines up with the controls around it.</summary>
internal sealed class FlushLabel : Label
{
    private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;

    public FlushLabel() => AutoSize = true;

    public override Size GetPreferredSize(Size proposedSize) =>
        TextRenderer.MeasureText(Text, Font, Size.Empty, Flags) + Padding.Size;

    protected override void OnPaint(PaintEventArgs e) =>
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Theme.Muted, Flags);
}
