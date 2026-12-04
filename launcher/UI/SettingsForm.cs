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

    private readonly AppSettings _settings;

    // Pill tabs, like the frame rate presets, over one page shown at a time.
    private readonly FlowLayoutPanel _tabs = new() { AutoSize = true, WrapContents = false, Margin = new Padding(3, 3, 3, Ui.Px(6)) };
    private readonly Panel _pages = new() { Margin = Padding.Empty };
    private readonly List<(RoundedButton Tab, Control Page)> _tabPages = [];

    public SettingsForm(AppSettings settings) : base("Settings", isDialog: true)
    {
        _settings = settings;

        AddPage("General", GeneralTab());
        AddPage("Launch options", LaunchTab());
        ShowPage(_tabPages[0].Page);

        // Changes apply as they are made, so there is nothing to confirm or cancel.
        var close = Ui.Button("Close", Close).AsSecondary();
        CancelButton = close;

        Controls.Add(Ui.Rows(1, [_tabs], [_pages], [close]));
    }

    // The pages share one spot, sized to the largest so switching doesn't resize the window.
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

    private TableLayoutPanel GeneralTab() => Ui.Rows(1,
        [Ui.Check("Disable VSync", _settings.DisableVSync, value => _settings.DisableVSync = value, Tips,
            "Lets the frame rate go above your monitor's refresh rate")],
        [Ui.Check("Power saving", _settings.PowerSave, value => _settings.PowerSave = value, Tips,
            $"Drops to {SharedState.BackgroundFps} FPS while the game is not the active window")],
        [Ui.Check("Start minimized to tray", _settings.StartMinimized, value => _settings.StartMinimized = value)],
        [Ui.Check("Close the unlocker when the game exits", _settings.AutoClose, value => _settings.AutoClose = value, Tips,
            "Only when the unlocker started the game")]);

    private TableLayoutPanel LaunchTab()
    {
        var width = Ui.Number(_settings.ResolutionWidth, AppSettings.MinResolution, AppSettings.MaxResolutionWidth, value => _settings.ResolutionWidth = value);
        var height = Ui.Number(_settings.ResolutionHeight, AppSettings.MinResolution, AppSettings.MaxResolutionHeight, value => _settings.ResolutionHeight = value);
        var customResolution = Ui.Check("Custom resolution", _settings.UseCustomResolution, value =>
        {
            _settings.UseCustomResolution = value;
            width.Enabled = height.Enabled = value;
        });
        width.Enabled = height.Enabled = _settings.UseCustomResolution;

        var resolution = new FlowLayoutPanel { AutoSize = true, Margin = Padding.Empty, WrapContents = false };
        resolution.Controls.AddRange([width, Ui.Label("×"), height]);

        var monitor = Ui.Number(_settings.Monitor, 0, AppSettings.MaxMonitor, value => _settings.Monitor = value);
        monitor.SetToolTip(Tips, "0 uses the game's own choice");

        return Ui.Rows(2,
            [Ui.Note("These apply when the game is started from the unlocker.")],
            [Ui.Label("Process priority"), Ui.Choice(_settings.Priority, PriorityLabels, value => _settings.Priority = value)],
            [Ui.Label("Display mode"), Ui.Choice(_settings.DisplayMode, DisplayModeLabels, value => _settings.DisplayMode = value)],
            [customResolution, resolution],
            [Ui.Label("Monitor"), monitor],
            [Ui.Label("Extra arguments"), Ui.TextInput(_settings.ExtraArguments, value => _settings.ExtraArguments = value)]);
    }

    private void AddPage(string title, Control page)
    {
        var tab = new RoundedButton { Text = title, AutoSize = true, Padding = new Padding(Ui.Px(8), 0, Ui.Px(8), 0), MinimumSize = new Size(0, Ui.Px(30)), Margin = new Padding(0, 0, Ui.Px(6), 0) };
        tab.Click += (_, _) => ShowPage(page);
        _tabs.Controls.Add(tab);

        page.Dock = DockStyle.Fill;
        _pages.Controls.Add(page);
        _tabPages.Add((tab, page));
    }

    private void ShowPage(Control page)
    {
        foreach (var (tab, tabPage) in _tabPages)
        {
            Theme.StyleChip(tab, tabPage == page);
            tabPage.Visible = tabPage == page;
        }
    }
}
