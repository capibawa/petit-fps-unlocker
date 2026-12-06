namespace PetitFpsUnlocker.UI;

internal sealed class AboutDialog : ToolWindow
{
    public AboutDialog(Icon icon) : base("About", isDialog: true)
    {
        var close = Ui.Button("Close", Close).AsSecondary();
        CancelButton = close;

        var layout = Ui.Rows(1,
            [Header(icon)],
            [new SettingsCard(Theme.SemiBoldFont)
                .Add("capibawa", "Author", new GitHubLink("capibawa/petit-fps-unlocker", "Petit FPS Unlocker on GitHub"))
                .Add("Nunito", "Font, under the SIL Open Font License", new GitHubLink("googlefonts/nunito", "Nunito on GitHub"))],
            [close]);
        layout.Padding = new Padding(Ui.Px(14), Ui.Px(14), Ui.Px(14), Ui.Px(12));
        Controls.Add(layout);

        // Rather than the first link, so Enter closes instead of opening a browser.
        ActiveControl = close;
    }

    // The app's icon beside its name, version and license.
    private FlowLayoutPanel Header(Icon icon)
    {
        var size = Ui.Px(48);
        var picture = new PictureBox
        {
            Image = new Icon(icon, size, size).ToBitmap(),
            Size = new Size(size, size),
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 0, Ui.Px(12), 0),
        };
        FormClosed += (_, _) => picture.Image.Dispose();

        var text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = Padding.Empty,
            Controls =
            {
                new FlushLabel { Text = Application.ProductName, Font = new Font(Theme.FontFamily, 14f, FontStyle.Bold), Margin = Padding.Empty },
                Ui.Description($"Version {Application.ProductVersion} · MIT license"),
            },
        };

        return new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(Ui.Px(4), 0, 3, Ui.Px(14)),
            Controls = { picture, text },
        };
    }
}
