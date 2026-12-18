using System.ComponentModel;
using System.Diagnostics;
using PetitFpsUnlocker.Updates;

namespace PetitFpsUnlocker.UI;

/// <summary>Offers a newer release. Closes with OK once the new version has started, and the app should exit.</summary>
internal sealed class UpdateDialog : ToolWindow
{
    private readonly Release _release;
    private readonly RoundedButton _update;
    private readonly CancellationTokenSource _cancel = new();

    public UpdateDialog(Release release) : base("Update", isDialog: true)
    {
        _release = release;
        var version = release.Version.ToString(3);
        var current = UpdateChecker.CurrentVersion.ToString(3);

        var canInstall = Updater.CanReplaceSelf && release.Exe is not null;
        _update = Ui.Button(canInstall ? "Update" : "Download", canInstall ? Install : OpenReleasePageAndClose).AsPrimary();
        var later = Ui.Button("Later", Close).AsSecondary();
        CancelButton = later;

        SetDialogContent(
            [Header($"Version {version} is available", canInstall
                ? $"You have {current}. Updating takes a few seconds, then the unlocker restarts."
                : $"You have {current}. Download the new version from GitHub and replace this one.")],
            [new SettingsCard(Theme.SemiBoldFont)
                .Add("What's new", "See what changed, on GitHub", new GitHubLink(release.PagePath, $"Release notes for {version} on GitHub"))],
            [ButtonRow(underHeader: false, _update, later)]);
        ActiveControl = _update;
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        _cancel.Cancel();
        base.OnFormClosing(e);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            _cancel.Dispose();
        base.Dispose(disposing);
    }

    private async void Install()
    {
        _update.Enabled = false;
        _update.Text = "Downloading…";
        try
        {
            await Updater.InstallAsync(_release, _cancel.Token);
            DialogResult = DialogResult.OK;
        }
        catch (OperationCanceledException) when (_cancel.IsCancellationRequested)
        {
            // Closed while downloading.
        }
        catch (Win32Exception)
        {
            // Installed, so this version exits all the same.
            MessageDialog.Inform(this, "Updated, but couldn't restart", "Open the unlocker again to use the new version.");
            DialogResult = DialogResult.OK;
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException or InvalidDataException or IOException or UnauthorizedAccessException)
        {
            _update.Text = "Update";
            _update.Enabled = true;
            if (MessageDialog.Ask(this, "Couldn't update", FailureReason(e), "Open download page"))
                OpenReleasePageAndClose();
        }
    }

    private static string FailureReason(Exception e) => e switch
    {
        InvalidDataException => "The download didn't match the release, so nothing was changed. Try again.",
        UnauthorizedAccessException => "The unlocker can't change files in its folder.",
        IOException => "The unlocker couldn't replace its own file.",
        _ => "The download didn't finish. Check your connection and try again.",
    };

    private void OpenReleasePageAndClose()
    {
        Process.Start(new ProcessStartInfo(_release.PageUrl) { UseShellExecute = true });
        Close();
    }
}
