using System.Diagnostics;
using PetitFpsUnlocker.Game;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

/// <summary>Edits <see cref="AppSettings"/> in place; changes apply immediately and are saved on close.</summary>
internal sealed class SettingsForm : ToolWindow
{
    private static readonly Dictionary<ProcessPriorityClass, string> PriorityLabels = new()
    {
        [ProcessPriorityClass.High] = "High",
        [ProcessPriorityClass.AboveNormal] = "Above normal",
        [ProcessPriorityClass.Normal] = "Normal",
        [ProcessPriorityClass.BelowNormal] = "Below normal",
        [ProcessPriorityClass.Idle] = "Low",
    };

    private static readonly Dictionary<DisplayMode, string> DisplayModeLabels = new()
    {
        [DisplayMode.GameDefault] = "Game default",
        [DisplayMode.Windowed] = "Windowed",
        [DisplayMode.BorderlessWindow] = "Borderless window",
        [DisplayMode.FullscreenBorderless] = "Fullscreen (borderless)",
        [DisplayMode.FullscreenExclusive] = "Fullscreen (exclusive)",
    };

    private static readonly Dictionary<ColorTheme, string> ThemeLabels = new()
    {
        [ColorTheme.Cream] = "Cream",
        [ColorTheme.Sky] = "Sky",
        [ColorTheme.Lavender] = "Lavender",
        [ColorTheme.Strawberry] = "Strawberry",
        [ColorTheme.Peach] = "Peach",
        [ColorTheme.Mint] = "Mint",
    };

    private readonly AppSettings _settings;
    private readonly Label _gameLocation = Ui.Description("");

    private readonly ChipRow _tabs = new() { Margin = new Padding(3, 3, 3, Ui.Px(10)) };
    private readonly Panel _pages = new() { Margin = Padding.Empty };
    private readonly List<(RoundedButton Tab, Control Page)> _tabPages = [];

    public SettingsForm(AppSettings settings) : base("Settings", isDialog: true)
    {
        _settings = settings;

        AddPage("General", GeneralPage());
        AddPage("Launch options", LaunchPage());
        ShowPage(_tabPages[0].Page);

        var close = Ui.Button("Close", Close).AsSecondary();
        CancelButton = close;

        var layout = Ui.Rows(1, [_tabs], [_pages], [close]);
        layout.Padding = new Padding(Ui.Px(14), Ui.Px(10), Ui.Px(14), Ui.Px(12));
        Controls.Add(layout);
    }

    // Sized to the largest page, so switching tabs doesn't resize the window.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        _pages.Size = _tabPages
            .Select(tab => tab.Page.GetPreferredSize(Size.Empty))
            .Aggregate((a, b) => new Size(Math.Max(a.Width, b.Width), Math.Max(a.Height, b.Height)));
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        SaveSettings(_settings);
        base.OnFormClosed(e);
    }

    private TableLayoutPanel GeneralPage() => Ui.Rows(1,
        [Ui.Heading("Game")],
        [GameCard()],
        [Ui.Heading("Frame rate")],
        [new SettingsCard()
            .Add("Disable VSync", "Lets the frame rate go above your monitor's refresh rate",
                Ui.Toggle(_settings.DisableVSync, value => _settings.DisableVSync = value))
            .Add("Limit FPS in background", "While another window is active", BackgroundFpsInput())],
        [Ui.Heading("Unlocker")],
        [new SettingsCard()
            .Add("Theme", Ui.Choice(_settings.Theme, ThemeLabels, theme => Theme.SetPalette(_settings.Theme = theme)))
            .Add("Start minimized", "Opens in the tray instead of a window",
                Ui.Toggle(_settings.StartMinimized, value => _settings.StartMinimized = value))
            .Add("Close with the game", "Exits when a game it started closes",
                Ui.Toggle(_settings.AutoClose, value => _settings.AutoClose = value))
            .Add("Check for updates", "Looks for a new version on GitHub at startup",
                Ui.Toggle(_settings.CheckForUpdates, value => _settings.CheckForUpdates = value))]);

    private TableLayoutPanel LaunchPage()
    {
        var note = Ui.Note("These apply when the unlocker starts the game.");
        note.Margin = new Padding(3, 0, 3, Ui.Px(12));

        return Ui.Rows(1,
            [note],
            [Ui.Heading("Display")],
            [new SettingsCard()
                .Add("Display mode", Ui.Choice(_settings.DisplayMode, DisplayModeLabels, value => _settings.DisplayMode = value))
                .Add("Monitor", MonitorChoice())
                .Add("Custom resolution", "Instead of the game's own", ResolutionInput())],
            [Ui.Heading("Process")],
            [new SettingsCard()
                .Add("Priority", Ui.Choice(_settings.Priority, PriorityLabels, value => _settings.Priority = value))
                .Add("Extra arguments", "Passed to the game as is", Ui.TextInput(_settings.ExtraArguments, value => _settings.ExtraArguments = value))]);
    }

    // Narrower than the longest description, so changing the path never resizes the window.
    private static int GameLocationWidth => Ui.Px(280);

    private SettingsCard GameCard()
    {
        ShowGameLocation();
        return new SettingsCard().Add("Game location", _gameLocation, Ui.Button("Change…", ChangeGameLocation).AsSecondary());
    }

    private void ShowGameLocation()
    {
        var found = GameLocator.IsGameExecutable(_settings.GamePath);
        _gameLocation.Text = found ? Ui.CompactPath(GameFolder(_settings.GamePath), _gameLocation.Font, GameLocationWidth) : "Detected when you start the game";
        Tips.SetToolTip(_gameLocation, found ? _settings.GamePath : null);
    }

    // The game's folder, as its executable's name never changes.
    private static string GameFolder(string path) => Path.GetDirectoryName(path) ?? path;

    // Offers the installs found, the current one ticked, under the path; with none found, goes straight to browsing.
    private void ChangeGameLocation()
    {
        var installs = GameLocator.FindInstallations();
        if (installs.Count == 0)
        {
            BrowseForGame();
            return;
        }

        var menu = Ui.ContextMenu();
        foreach (var path in installs)
        {
            var text = Ui.CompactPath(GameFolder(path), Control.DefaultFont, GameLocationWidth).Replace("&", "&&"); // & marks a shortcut key in menus
            var item = Ui.MenuItem(text, () => SetGameLocation(path));
            item.Checked = path.Equals(_settings.GamePath, StringComparison.OrdinalIgnoreCase);
            // The full path, under the row, in the window's tooltip rather than the menu's own, which isn't themed.
            item.MouseHover += (_, _) =>
            {
                Tips.SetToolTip(menu, path);
                Tips.Show(path, menu, Theme.MenuTextInset - Ui.Px(8), item.Bounds.Bottom + Ui.Px(2));
            };
            item.MouseLeave += (_, _) =>
            {
                Tips.Hide(menu);
                Tips.SetToolTip(menu, null);
            };
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(Ui.MenuItem("Browse…", BrowseForGame));
        menu.Closed += (_, _) =>
        {
            Tips.Hide(menu);
            Tips.SetToolTip(menu, null);
            BeginInvoke(menu.Dispose);
        };
        // With its text in line with the path's.
        menu.Show(_gameLocation, new Point(-Theme.MenuTextInset, _gameLocation.Height + Ui.Px(4)));
    }

    private void BrowseForGame()
    {
        if (GameFilePicker.Pick(this) is { } path)
            SetGameLocation(path);
    }

    private void SetGameLocation(string path)
    {
        _settings.GamePath = path;
        ShowGameLocation();
    }

    // Width × height, and the switch that turns them on.
    private FlowLayoutPanel ResolutionInput() => Switched(_settings.UseCustomResolution, value => _settings.UseCustomResolution = value,
        Ui.Number(_settings.ResolutionWidth, AppSettings.MinResolution, AppSettings.MaxResolutionWidth, value => _settings.ResolutionWidth = value),
        Ui.Label("×"),
        Ui.Number(_settings.ResolutionHeight, AppSettings.MinResolution, AppSettings.MaxResolutionHeight, value => _settings.ResolutionHeight = value));

    // The background frame rate, and the switch that turns it on.
    private FlowLayoutPanel BackgroundFpsInput() => Switched(_settings.LimitBackgroundFps, value => _settings.LimitBackgroundFps = value,
        Ui.Number(_settings.BackgroundFps, AppSettings.MinFps, AppSettings.MaxFps, value => _settings.BackgroundFps = value),
        Ui.Label("FPS"));

    // Fields followed by a switch that enables them.
    private static FlowLayoutPanel Switched(bool on, Action<bool> onChange, params Control[] fields)
    {
        var group = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Enabled = on,
            Margin = new Padding(0, 0, Ui.Px(12), 0),
        };
        group.Controls.AddRange(fields);

        var toggle = Ui.Toggle(on, value => onChange(group.Enabled = value));
        toggle.Anchor = AnchorStyles.None; // centred on the fields
        // Flush right, like the controls in the other rows.
        toggle.Margin = toggle.Margin with { Right = 0 };

        return new FlowLayoutPanel { AutoSize = true, WrapContents = false, Controls = { group, toggle } };
    }

    // Unity numbers monitors from 1; 0 keeps the game's own choice.
    private ChoiceBox MonitorChoice()
    {
        var count = Math.Clamp(Math.Max(Screen.AllScreens.Length, _settings.Monitor), 1, AppSettings.MaxMonitor);
        string[] labels = ["Game default", .. Enumerable.Range(1, count).Select(monitor => $"Monitor {monitor}")];
        var choice = new ChoiceBox(labels, _settings.Monitor) { Width = Ui.ChoiceWidth };
        choice.SelectedIndexChanged += index => _settings.Monitor = index;
        return choice;
    }

    private void AddPage(string title, TableLayoutPanel page)
    {
        var tab = Ui.Chip(title, () => ShowPage(page));
        _tabs.Controls.Add(tab);

        page.Padding = Padding.Empty;
        page.Dock = DockStyle.Fill;
        _pages.Controls.Add(page);
        _tabPages.Add((tab, page));
    }

    private void ShowPage(Control page)
    {
        foreach (var (tab, tabPage) in _tabPages)
        {
            if (tabPage == page)
                _tabs.Select(tab);
            tabPage.Visible = tabPage == page;
        }
    }
}
