using System.Diagnostics;

namespace PetitFpsUnlocker.UI;

internal static class AboutDialog
{
    private const string AuthorUrl = "https://github.com/capibawa";
    private const string UpstreamUrl = "https://github.com/34736384/genshin-fps-unlock";

    public static void Show(IWin32Window owner)
    {
        var page = new TaskDialogPage
        {
            Caption = "About",
            Heading = $"{Application.ProductName} {Application.ProductVersion}",
            Text = $"By <a href=\"{AuthorUrl}\">capibawa</a>. Free and open source under the MIT license.\n\n" +
                $"Adapted from <a href=\"{UpstreamUrl}\">genshin-fps-unlock</a> by 34736384.",
            EnableLinks = true,
            Icon = TaskDialogIcon.Information,
            Buttons = { TaskDialogButton.OK },
        };
        page.LinkClicked += (_, e) => Process.Start(new ProcessStartInfo(e.LinkHref) { UseShellExecute = true });

        TaskDialog.ShowDialog(owner, page);
    }
}
