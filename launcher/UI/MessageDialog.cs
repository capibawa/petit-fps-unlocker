namespace PetitFpsUnlocker.UI;

/// <summary>A themed stand-in for <see cref="MessageBox"/>.</summary>
internal sealed class MessageDialog : ToolWindow
{
    private MessageDialog(string title, string message, string accept, string? cancel) : base(Application.ProductName!, isDialog: true)
    {
        var acceptButton = Ui.Button(accept, () => DialogResult = DialogResult.OK);
        Control[] buttons = [acceptButton];
        if (cancel is null)
        {
            CancelButton = acceptButton.AsSecondary();
        }
        else
        {
            acceptButton.AsPrimary();
            var cancelButton = Ui.Button(cancel, Close).AsSecondary();
            CancelButton = cancelButton;
            buttons = [acceptButton, cancelButton];
        }

        SetDialogContent([Header(title, message)], [ButtonRow(underHeader: true, buttons)]);
        ActiveControl = acceptButton;
    }

    /// <param name="owner">The window it belongs to, or null before there is one.</param>
    public static void Inform(Form? owner, string title, string message)
    {
        using var dialog = new MessageDialog(title, message, "OK", null);
        dialog.ShowDialog(owner);
    }

    /// <summary>True if <paramref name="accept"/> was chosen.</summary>
    public static bool Ask(Form owner, string title, string message, string accept, string cancel = "Cancel")
    {
        using var dialog = new MessageDialog(title, message, accept, cancel);
        return dialog.ShowDialog(owner) == DialogResult.OK;
    }
}
