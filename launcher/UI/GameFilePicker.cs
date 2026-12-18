using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.UI;

internal static class GameFilePicker
{
    /// <summary>Asks for the game's executable until the user picks a real install or cancels.</summary>
    public static string? Pick(Form owner)
    {
        using var dialog = new OpenFileDialog
        {
            Title = $"Find {GameLocator.ExecutableName}",
            Filter = $"Petit Planet|{GameLocator.ExecutableName}",
            FileName = GameLocator.ExecutableName,
        };

        while (dialog.ShowDialog(owner) == DialogResult.OK)
        {
            if (GameLocator.IsGameExecutable(dialog.FileName))
                return dialog.FileName;

            MessageDialog.Inform(owner, "That isn't a Petit Planet install", $"Select {GameLocator.ExecutableName} inside the game folder.");
        }
        return null;
    }
}
