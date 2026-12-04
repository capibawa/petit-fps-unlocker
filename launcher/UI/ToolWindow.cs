namespace PetitFpsUnlocker.UI;

/// <summary>
/// A fixed-size window that sizes itself to its content. Fonts and auto-sized controls already
/// follow the monitor's DPI; the few fixed widths go through <see cref="Ui.Px"/>.
/// </summary>
internal abstract class ToolWindow : Form
{
    /// <summary>The window's tooltips, disposed with it.</summary>
    protected ToolTip Tips { get; } = new();

    protected ToolWindow(string title, bool isDialog)
    {
        Text = title;
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MaximizeBox = false;

        if (isDialog)
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Tips.Dispose();
        base.Dispose(disposing);
    }
}
