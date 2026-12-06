using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

/// <summary>A fixed-size window that sizes itself to its content.</summary>
internal abstract class ToolWindow : Form
{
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

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ClearFocusOnClick(this);
    }

    // Clicks on empty space or labels take focus off a field, which commits it.
    private void ClearFocusOnClick(Control parent)
    {
        parent.MouseDown += (_, _) => ActiveControl = null;
        foreach (Control control in parent.Controls)
        {
            if (control is Label or (Panel and not RoundedField))
                ClearFocusOnClick(control);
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
