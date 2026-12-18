using PetitFpsUnlocker.Game;
using PetitFpsUnlocker.Settings;
using PetitFpsUnlocker.UI;
using PetitFpsUnlocker.Updates;

namespace PetitFpsUnlocker;

internal static class Program
{
    private const string InstanceMutexName = "PetitFpsUnlocker.Instance";
    // Signalled by a second launch so the running instance comes to the front instead.
    private const string ShowEventName = "PetitFpsUnlocker.Show";

    [STAThread]
    private static void Main(string[] args)
    {
        if (File.Exists(Path.Combine(AppContext.BaseDirectory, GameLocator.ExecutableName)))
        {
            MessageBox.Show("Don't put the unlocker in the game folder. Move it somewhere else and run it from there.",
                Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Updater.FinishUpdate(args);

        using var instance = new Mutex(initiallyOwned: true, InstanceMutexName, out var isFirstInstance);
        using var showRequest = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
        if (!isFirstInstance)
        {
            showRequest.Set();
            return;
        }

        LegacyStub.DeleteFiles();

        ApplicationConfiguration.Initialize();
        Theme.Apply();

        var settings = SettingsStore.Load(out var setAside);
        Theme.SetPalette(settings.Theme);
        if (setAside is not null)
        {
            MessageDialog.Inform(null, "Your settings couldn't be read",
                $"The unlocker started with the defaults. The old file was kept as {Path.GetFileName(setAside)}, in %LOCALAPPDATA%\\PetitFpsUnlocker.");
        }
        using var form = new MainForm(settings);
        ThreadPool.RegisterWaitForSingleObject(showRequest, (_, _) => form.RestoreFromTray(), null, Timeout.Infinite, executeOnlyOnce: false);

        Application.Run(form);
    }
}
