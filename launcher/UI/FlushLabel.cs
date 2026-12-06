namespace PetitFpsUnlocker.UI;

/// <summary>
/// A label without <see cref="Label"/>'s text padding, so it lines up with the controls around it.
/// One line, unless a <see cref="Control.MaximumSize"/> width makes it wrap.
/// </summary>
internal sealed class FlushLabel : Label
{
    private const TextFormatFlags Flags = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;

    public FlushLabel() => AutoSize = true;

    private bool Wraps => MaximumSize.Width > 0;

    private TextFormatFlags FormatFlags => Flags | (Wraps ? TextFormatFlags.WordBreak : TextFormatFlags.SingleLine);

    public override Size GetPreferredSize(Size proposedSize)
    {
        var bounds = Wraps ? new Size(MaximumSize.Width - Padding.Horizontal, int.MaxValue) : Size.Empty;
        return TextRenderer.MeasureText(Text, Font, bounds, FormatFlags) + Padding.Size;
    }

    protected override void OnPaint(PaintEventArgs e) =>
        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, Enabled ? ForeColor : Theme.Muted, FormatFlags);
}
