using PetitFpsUnlocker.Game;

namespace PetitFpsUnlocker.UI;

/// <summary>Picks PetitPlanet.exe from the detected installs, by typing its path, or by browsing for it.</summary>
internal sealed class GameLocationDialog : ToolWindow
{
    private readonly TextBox _path;

    public string SelectedPath => _path.Text;

    public GameLocationDialog(string currentPath) : base("Game location", isDialog: true)
    {
        var found = GameLocator.FindInstallations();
        var hint = Ui.Label(found.Count switch
        {
            0 => $"No installation found. Browse for {GameLocator.ExecutableName}, or start the game and reopen this.",
            1 => $"Found the game. Keep this path, or browse for {GameLocator.ExecutableName}.",
            _ => $"Found {found.Count} installations. Pick one, or browse for {GameLocator.ExecutableName}.",
        });

        _path = new TextBox { Text = GameLocator.IsGameExecutable(currentPath) ? currentPath : found.FirstOrDefault() ?? "" };
        var pathField = new RoundedField(_path);
        pathField.Width = PathFieldWidth(hint.PreferredWidth, [.. found, _path.Text]);

        var ok = Ui.Button("OK", Confirm).AsPrimary();
        var browse = Ui.Button("Browse…", Browse).AsSecondary();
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

        var pathRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Controls = { pathField, browse } };

        // One column: the buttons line up with the right edge of the path row above them.
        List<Control[]> rows = [[hint]];
        if (found.Count > 1)
        {
            // Picking an install fills in the path, which stays editable.
            var current = found.ToList().FindIndex(path => path.Equals(_path.Text, StringComparison.OrdinalIgnoreCase));
            var installs = new ChoiceBox(found, Math.Max(0, current)) { Width = pathField.Width };
            installs.SelectedIndexChanged += index => _path.Text = found[index];
            rows.Add([installs]);
        }
        rows.AddRange([[pathRow], [buttons]]);
        Controls.Add(Ui.Rows(1, [.. rows]));
    }

    /// <summary>
    /// As wide as the hint above the field, so the two line up, unless a path needs more room to show in full.
    /// </summary>
    private int PathFieldWidth(int hintWidth, IEnumerable<string> paths)
    {
        // The field's padding, plus a little room so the end of the path isn't flush with the border.
        var chrome = RoundedField.HorizontalPadding + Ui.Px(4);
        var widestPath = paths.Select(path => TextRenderer.MeasureText(path, _path.Font).Width).DefaultIfEmpty(0).Max();
        return Math.Max(hintWidth, widestPath + chrome);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        _path.Select(0, 0); // show the start of the path rather than a selected tail
    }

    private void Browse()
    {
        using var dialog = new OpenFileDialog
        {
            Filter = $"Petit Planet|{GameLocator.ExecutableName}",
            FileName = GameLocator.ExecutableName,
        };

        if (dialog.ShowDialog(this) == DialogResult.OK)
            _path.Text = dialog.FileName;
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
