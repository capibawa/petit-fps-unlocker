using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.UI;

/// <summary>Picks PetitPlanet.exe from the detected installs, or by browsing for it.</summary>
internal sealed class GameLocationDialog : ToolWindow
{
    private readonly ComboBox _paths;

    public string SelectedPath => _paths.Text;

    public GameLocationDialog(string currentPath) : base("Game location", isDialog: true)
    {
        var found = GameLocator.FindInstallations();
        var hint = Ui.Label(found.Count > 0
            ? $"Found {found.Count} installation{(found.Count == 1 ? "" : "s")}. Pick one, or browse for {GameLocator.ExecutableName}."
            : $"No installation found. Browse for {GameLocator.ExecutableName}, or start the game and reopen this.");

        _paths = new ComboBox();
        _paths.Items.AddRange([.. found]);
        _paths.Text = GameLocator.IsGameExecutable(currentPath) ? currentPath : found.FirstOrDefault() ?? "";
        _paths.Width = PathBoxWidth(hint.PreferredWidth, [.. found, _paths.Text]);

        var ok = Ui.Button("OK", Confirm).AsPrimary();
        var browse = Ui.Button("Browse…", Browse).AsSecondary();
        browse.Padding = browse.Padding with { Top = 0, Bottom = 0 }; // as tall as the path box beside it
        var cancel = Ui.Button("Cancel", Close).AsSecondary();
        AcceptButton = ok;
        CancelButton = cancel;

        // Sized to its buttons and pinned right with no margin of its own, so Cancel lines up with Browse above it.
        var buttons = new FlowLayoutPanel
        {
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            WrapContents = false,
            FlowDirection = FlowDirection.RightToLeft,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, Ui.Px(6), 0, 0),
        };
        buttons.Controls.AddRange([cancel, ok]);

        var pathRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Controls = { _paths, browse } };

        // One column: the buttons line up with the right edge of the path row above them.
        Controls.Add(Ui.Rows(1,
            [hint],
            [pathRow],
            [buttons]));
    }

    /// <summary>
    /// As wide as the hint above the box, so the two line up, unless a path needs more room to show in full.
    /// </summary>
    private int PathBoxWidth(int hintWidth, IEnumerable<string> paths)
    {
        // The text sits between a small inset on the left and the drop-down arrow on the right.
        var chrome = SystemInformation.VerticalScrollBarWidth + Ui.Px(12);
        var widestPath = paths.Select(path => TextRenderer.MeasureText(path, _paths.Font).Width).DefaultIfEmpty(0).Max();
        return Math.Max(hintWidth, widestPath + chrome);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _paths.Select(0, 0); // show the start of the path rather than a selected tail
    }

    private void Browse()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = $"Petit Planet|{GameLocator.ExecutableName}",
            FileName = GameLocator.ExecutableName,
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            _paths.Text = dialog.FileName;
    }

    private void Confirm()
    {
        if (!GameLocator.IsGameExecutable(SelectedPath))
        {
            MessageBox.Show(this, $"That isn't a Petit Planet install.\nSelect {GameLocator.ExecutableName} inside the game folder.",
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        DialogResult = DialogResult.OK;
    }
}
