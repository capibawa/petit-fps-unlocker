using System.ComponentModel;
using PetitFpsUnlocker.Game;
using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

internal sealed class MainForm : ToolWindow
{
    private readonly AppSettings _settings;
    private readonly UnlockerSession _session;
    private readonly CancellationTokenSource _shutdown = new();

    private static readonly int[] PresetFps = [60, 120, 144, 240];

    private readonly NumberInput _fpsInput;
    // Preset chips and the frame rate each picks; null is Unlimited.
    private readonly List<(RoundedButton Chip, int? Fps)> _presets = [];
    private readonly StatusDot _statusDot = new();
    private readonly Label _status;
    private readonly NotifyIcon _tray;
    // Both start the game; they are disabled while it runs.
    private readonly RoundedButton _startButton;
    private readonly ToolStripMenuItem _startMenuItem;

    private bool _launchedGame;

    public MainForm(AppSettings settings) : base(Application.ProductName!, isDialog: false)
    {
        _settings = settings;
        _session = new UnlockerSession(settings, new Progress<SessionStatus>(ShowStatus));
        _session.GameFound += () => SetCanStartGame(false);
        _session.GameExited += OnGameExited;

        // Every size of the icon, so the title bar and tray use the hand-made small ones instead of a shrunk 32px.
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

        // Edge margins match the default control margin, so the row lines up with the input above and the button below.
        var chips = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(3, Ui.Px(6), 3, Ui.Px(6)) };
        foreach (var fps in PresetFps)
            chips.Controls.Add(Chip(fps.ToString(), fps));
        var unlimited = Chip("Unlimited", null);
        unlimited.Margin = Padding.Empty;
        Tips.SetToolTip(unlimited, "No frame rate cap, and VSync off. GPU usage will be as high as the game allows.");
        chips.Controls.Add(unlimited);

        _status = new FlushLabel { Margin = new Padding(Ui.Px(7), 0, 0, 0) };
        // Centred on the first line of the text beside it.
        _statusDot.Margin = new Padding(0, (_status.Font.Height - _statusDot.Height + 1) / 2, 0, 0);
        var statusLine = new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = new Padding(3, Ui.Px(4), 3, Ui.Px(8)),
            Controls = { _statusDot, _status },
        };
        _startButton = Ui.Button("Start Game", StartGame).AsPrimary();
        _startMenuItem = Ui.MenuItem("Start Game", StartGame);

        var layout = Ui.Rows(2,
            [Ui.Note("Target frame rate")],
            [new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = Padding.Empty, Controls = { _fpsInput, unit } }],
            [chips],
            [statusLine],
            [Ui.Check("Start game automatically", settings.AutoStart, value => settings.AutoStart = value, Tips,
                "Start the game when the unlocker opens"),
             _startButton]);
        layout.Padding = new Padding(Ui.Px(14), Ui.Px(10), Ui.Px(14), Ui.Px(12));
        Controls.Add(layout);

        var menu = new MenuStrip { Items = { Ui.Menu("Options",
            Ui.MenuItem("Settings…", ShowSettings),
            Ui.MenuItem("Game location…", () => ChooseGameLocation()),
            Ui.MenuItem("About", () => AboutDialog.Show(this))) } };
        Controls.Add(menu);
        MainMenuStrip = menu;

        _tray = new NotifyIcon
        {
            Icon = new Icon(Icon, SystemInformation.SmallIconSize),
            Text = Text,
            ContextMenuStrip = Ui.ContextMenu(
                Ui.MenuItem("Show", RestoreFromTray),
                _startMenuItem,
                Ui.MenuItem("Exit", Close)),
        };
        _tray.DoubleClick += (_, _) => RestoreFromTray();

        UpdateFpsControls();
        ClearFocusOnClick(this);
    }

    /// <summary>
    /// Makes a click on <paramref name="parent"/>'s empty space or labels take focus off the number, which commits it.
    /// They can't take focus themselves, so the number would otherwise keep it.
    /// </summary>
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

        // A game that is already open gets attached to like any other; only a manual start warns about it.
        if (_settings.AutoStart && !GameLocator.IsGameRunning())
            StartGame();
        else if (_settings.StartMinimized)
            BeginInvoke(MinimizeToTray);
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);
        // Don't open with the number selected and the caret in it.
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
        _status.Text = status.Text;
        _status.ForeColor = status.State == SessionState.Waiting ? Theme.Muted : Theme.Text;
        _statusDot.ForeColor = status.State switch
        {
            SessionState.Active => Theme.Success,
            SessionState.Error => Theme.Error,
            _ => Theme.Idle,
        };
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
        var chip = new RoundedButton
        {
            Text = text,
            AutoSize = true,
            Padding = new Padding(Ui.Px(6), 0, Ui.Px(6), 0),
            MinimumSize = new Size(Ui.Px(54), Ui.Px(32)),
            Margin = new Padding(0, 0, Ui.Px(6), 0),
        };
        chip.Click += (_, _) => SelectFps(fps);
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
        foreach (var (chip, fps) in _presets)
            Theme.StyleChip(chip, fps == _settings.SelectedFps);

        _fpsInput.Value = _settings.FpsTarget;
        // The number stays editable while Unlimited is on, dimmed to show it isn't in effect.
        _fpsInput.Dimmed = _settings.SelectedFps is null;
    }

    private void StartGame()
    {
        if (!GameLocator.IsGameExecutable(_settings.GamePath) && !ChooseGameLocation())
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
            // Right away, rather than when the session next looks for the game.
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

    private bool ChooseGameLocation()
    {
        using var dialog = new GameLocationDialog(_settings.GamePath);
        if (dialog.ShowDialog(this) != DialogResult.OK)
            return false;

        _settings.GamePath = dialog.SelectedPath;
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
