namespace PetitFpsUnlocker.UI;

internal sealed class AboutDialog : ToolWindow
{
    public AboutDialog(Icon icon) : base("About", isDialog: true)
    {
        var close = Ui.Button("Close", Close).AsSecondary();
        CancelButton = close;

        SetDialogContent(
            [AppHeader(icon, Application.ProductName!, $"Version {Application.ProductVersion} · MIT license")],
            [new SettingsCard(Theme.SemiBoldFont)
                .Add("capibawa", "Author", new GitHubLink("capibawa/petit-fps-unlocker", "Petit FPS Unlocker on GitHub"))
                .Add("Nunito", "Font, under the SIL Open Font License", new GitHubLink("googlefonts/nunito", "Nunito on GitHub"))],
            [close]);

        // Rather than the first link, so Enter closes instead of opening a browser.
        ActiveControl = close;
    }
}
