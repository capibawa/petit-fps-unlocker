using System.ComponentModel;
using PetitFpsUnlocker.Game;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

internal sealed class MainForm : ToolWindow
{
    private static readonly int[] PresetFps = [60, 120, 144, 240];

    private readonly AppSettings _settings;
    private readonly UnlockerSession _session;
    private readonly CancellationTokenSource _shutdown = new();

    private readonly NumberInput _fpsInput;
    private readonly ChipRow _chips = new();
    // Null is Unlimited.
    private readonly List<(RoundedButton Chip, int? Fps)> _presets = [];
    private readonly StatusDot _statusDot = new();
    private readonly Label _status;
    private readonly NotifyIcon _tray;
    private readonly RoundedButton _startButton;
    private readonly ToolStripMenuItem _startMenuItem;

    private bool _launchedGame;
    private SessionState? _shownState;

    public MainForm(AppSettings settings) : base(Application.ProductName!, isDialog: false)
    {
        _settings = settings;
        _session = new UnlockerSession(settings, new Progress<SessionStatus>(ShowStatus));
        _session.GameFound += () => SetCanStartGame(false);
        _session.GameExited += OnGameExited;

        // Every size, so the title bar and tray get the hand-made small icons rather than a shrunk 32px one.
        using (var icon = typeof(MainForm).Assembly.GetManifestResourceStream("icon.ico")!)
            Icon = new Icon(icon);

        _fpsInput = new NumberInput(AppSettings.MinFps, AppSettings.MaxFps, settings.FpsTarget, new Font(Theme.FontFamily, 20f, FontStyle.Bold), Ui.Px(80));
        _fpsInput.ValueCommitted += fps => SelectFps(fps);
        _fpsInput.SetToolTip(Tips, $"Type a frame rate ({AppSettings.MinFps}–{AppSettings.MaxFps}), or use the arrow keys or mouse wheel");

        var unit = new Label
        {
            Text = "FPS",
            AutoSize = true,
            Font = new Font(Theme.FontFamily, 13f, FontStyle.Bold),
            ForeColor = Theme.Muted,
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
            Margin = new Padding(Ui.Px(2), 0, 0, Ui.Px(6)),
        };

        // Side margins match the default, so the row lines up with the rows around it.
        _chips.Margin = new Padding(3, Ui.Px(6), 3, Ui.Px(6));
        foreach (var fps in PresetFps)
            _chips.Controls.Add(Chip(fps.ToString(), fps));
        var unlimited = Chip("Unlimited", null);
        unlimited.Margin = Padding.Empty;
        Tips.SetToolTip(unlimited, "No frame rate cap, and VSync off. GPU usage will be as high as the game allows.");
        _chips.Controls.Add(unlimited);

        // The room around the dot stands in for the line's left margin and part of the gap after it.
        _status = new FlushLabel { Margin = new Padding(Ui.Px(7) - StatusDot.Inset, 0, 0, 0) };
        // Centred on the first line of the text beside it.
        _statusDot.Margin = new Padding(0, (_status.Font.Height - _statusDot.Height + 1) / 2, 0, 0);
        var statusLine = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(0, Ui.Px(4), 3, Ui.Px(8)),
            Controls = { _statusDot, _status },
        };
        // Semibold like the settings window's section headings.
        var heading = Ui.Note("Target frame rate");
        heading.Font = Theme.SemiBoldFont;

        _startButton = Ui.Button("Start Game", StartGame).AsPrimary();
        _startMenuItem = Ui.MenuItem("Start Game", StartGame);

        var layout = Ui.Rows(2,
            [heading],
            [new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Controls = { _fpsInput, unit } }],
            [_chips],
            [statusLine],
            [Ui.Check("Start game automatically", settings.AutoStart, value => settings.AutoStart = value, Tips,
                "Start the game when the unlocker opens"),
             _startButton]);
        layout.Padding = new Padding(Ui.Px(14), Ui.Px(10), Ui.Px(14), Ui.Px(12));
        Controls.Add(layout);

        var menu = new MenuStrip { Items = { Ui.Menu("Options",
            Ui.MenuItem("Settings…", ShowSettings),
            Ui.MenuItem("About", ShowAbout)) } };
        // With its text in line with the window's left edge.
        var contentLeft = layout.Padding.Left + heading.Margin.Left;
        menu.Padding = menu.Padding with { Left = contentLeft - menu.Items[0].Margin.Left - Theme.BarTextInset };
        Controls.Add(menu);
        MainMenuStrip = menu;

        _tray = new NotifyIcon
        {
            Icon = new Icon(Icon, SystemInformation.SmallIconSize),
            Text = Text,
            ContextMenuStrip = Ui.TrayMenu(
                Ui.MenuItem("Show App", RestoreFromTray),
                _startMenuItem,
                new ToolStripSeparator(),
                Ui.MenuItem("Exit", Close)),
        };
        _tray.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
                RestoreFromTray();
        };

        UpdateFpsControls();
        ClearFocusOnClick(this);
    }

    // Clicks on empty space or labels take focus off the number, which commits it.
    private void ClearFocusOnClick(Control parent)
    {
        parent.MouseDown += (_, _) => ActiveControl = null;
        foreach (Control control in parent.Controls)
        {
            if (control is Label or Panel)
                ClearFocusOnClick(control);
        }
    }

    public void RestoreFromTray()
    {
        if (!IsHandleCreated)
            return;

        if (InvokeRequired)
        {
            BeginInvoke(RestoreFromTray);
            return;
        }

        _tray.Visible = false;
        Show();
        WindowState = FormWindowState.Normal;
        ShowInTaskbar = true;
        Activate();
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        _ = RunSessionAsync();

        // A game that is already open is attached to, not started again.
        if (_settings.AutoStart && !GameLocator.IsGameRunning())
            StartGame();
        else if (_settings.StartMinimized)
            BeginInvoke(MinimizeToTray);
    }

    // Otherwise activating the window would focus its first control, the number.
    protected override void OnActivated(EventArgs e)
    {
        base.OnActivated(e);
        ActiveControl = null;
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (WindowState == FormWindowState.Minimized)
            MinimizeToTray();
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        _shutdown.Cancel();
        _tray.Icon?.Dispose();
        _tray.Dispose();
        SaveSettings(_settings);
        base.OnFormClosed(e);
    }

    private async Task RunSessionAsync()
    {
        try
        {
            await _session.RunAsync(_shutdown.Token);
        }
        catch (OperationCanceledException)
        {
            // Closing.
        }
        catch (Exception e)
        {
            ShowStatus(new SessionStatus(SessionState.Error, $"Stopped: {e.Message}"));
        }
    }

    private void ShowStatus(SessionStatus status)
    {
        // Marks the moment the unlock takes hold.
        if (status.State == SessionState.Active && _shownState != SessionState.Active)
            _statusDot.Ripple();
        _shownState = status.State;

        _status.Text = status.Text;
        _status.ForeColor = status.State == SessionState.Waiting ? Theme.Muted : Theme.Text;
        _statusDot.ForeColor = status.State switch
        {
            SessionState.Active => Theme.Success,
            SessionState.Error => Theme.Error,
            _ => Theme.Idle,
        };

        // So hovering the tray icon says how it's going. NotifyIcon refuses text past 127 characters.
        var tip = $"{Text}\n{status.Text}";
        _tray.Text = tip.Length <= 127 ? tip : tip[..126] + "…";
    }

    private void SetCanStartGame(bool canStart) => _startButton.Enabled = _startMenuItem.Enabled = canStart;

    private void OnGameExited()
    {
        SetCanStartGame(true);

        // Deferred, so the session loop finishes its step before the form shuts it down.
        if (_settings.AutoClose && _launchedGame)
            BeginInvoke(Close);
    }

    private RoundedButton Chip(string text, int? fps)
    {
        var chip = Ui.Chip(text, () => SelectFps(fps));
        _presets.Add((chip, fps));
        return chip;
    }

    private void SelectFps(int? fps)
    {
        _settings.SelectFps(fps);
        UpdateFpsControls();
    }

    private void UpdateFpsControls()
    {
        // None, for a frame rate typed in that isn't a preset.
        _chips.Select(_presets.FirstOrDefault(preset => preset.Fps == _settings.SelectedFps).Chip);

        _fpsInput.Value = _settings.FpsTarget;
        // Dimmed, not disabled, while Unlimited is on.
        _fpsInput.Dimmed = _settings.SelectedFps is null;
    }

    private void StartGame()
    {
        if (!GameLocator.IsGameExecutable(_settings.GamePath) && !LocateGame())
            return;

        if (GameLocator.IsGameRunning())
        {
            MessageBox.Show(this, "The game is already running.", Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        try
        {
            GameLauncher.Start(_settings);
            _launchedGame = true;
            SetCanStartGame(false);
            MinimizeToTray();
        }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            MessageBox.Show(this, $"Could not start the game:\n{e.Message}", Text, MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    private void ShowSettings()
    {
        using var dialog = new SettingsForm(_settings);
        dialog.ShowDialog(this);
    }

    private void ShowAbout()
    {
        using var dialog = new AboutDialog(Icon!);
        dialog.ShowDialog(this);
    }

    // The first install found, or else one the user picks.
    private bool LocateGame()
    {
        if ((GameLocator.FindInstallations().FirstOrDefault() ?? GameFilePicker.Pick(this)) is not { } path)
            return false;

        _settings.GamePath = path;
        SaveSettings(_settings);
        return true;
    }

    private void MinimizeToTray()
    {
        _tray.Visible = true;
        ShowInTaskbar = false;
        Hide();
    }
}
