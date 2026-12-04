using PetitFpsUnlocker.Settings;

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
        Theme.StyleWindow(this);
        Theme.Style(Tips);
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

    /// <summary>Saves <paramref name="settings"/>, telling the user if that fails.</summary>
    protected void SaveSettings(AppSettings settings)
    {
        try
        {
            SettingsStore.Save(settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Could not save settings:\n{e.Message}", Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Tips.Dispose();
        base.Dispose(disposing);
    }
}
