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

    private readonly TabControl _tabs = new();

    public SettingsForm(AppSettings settings) : base("Settings", isDialog: true)
    {
        _settings = settings;

        _tabs.TabPages.Add(Page("General", GeneralTab()));
        _tabs.TabPages.Add(Page("Launch options", LaunchTab()));

        // Changes apply as they are made, so there is nothing to confirm or cancel.
        var close = Ui.Button("Close", Close).AsSecondary();
        CancelButton = close;

        Controls.Add(Ui.Rows(1, [_tabs], [close]));
    }

    // A tab control doesn't size itself to its pages, so fit it to the largest one once DPI scaling has run.
    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);

        var content = _tabs.TabPages.Cast<TabPage>()
            .Select(page => page.Controls[0].GetPreferredSize(Size.Empty))
            .Aggregate((a, b) => new Size(Math.Max(a.Width, b.Width), Math.Max(a.Height, b.Height)));
        var chrome = _tabs.Size - _tabs.DisplayRectangle.Size;
        _tabs.Size = content + chrome;
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _settings.Normalize();
        SettingsStore.Save(_settings);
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
        Tips.SetToolTip(monitor, "0 uses the game's own choice");

        return Ui.Rows(2,
            [Ui.Note("These apply when the game is started from the unlocker.")],
            [Ui.Label("Process priority"), Ui.Choice(_settings.Priority, PriorityLabels, value => _settings.Priority = value)],
            [Ui.Label("Display mode"), Ui.Choice(_settings.DisplayMode, DisplayModeLabels, value => _settings.DisplayMode = value)],
            [customResolution, resolution],
            [Ui.Label("Monitor"), monitor],
            [Ui.Label("Extra arguments"), Ui.TextInput(_settings.ExtraArguments, value => _settings.ExtraArguments = value)]);
    }

    private static TabPage Page(string title, Control content)
    {
        var page = new TabPage(title) { UseVisualStyleBackColor = true };
        page.Controls.Add(content);
        return page;
    }
}
