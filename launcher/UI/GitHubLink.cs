using System.Diagnostics;
using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>The GitHub mark, as a button that opens a page on GitHub.</summary>
internal sealed class GitHubLink : Control
{
    // Octicons' mark-github-24 (MIT, © GitHub), on a 24-unit grid, as a start point and then cubic Béziers.
    private static readonly float[] Mark =
    [
        10.226f, 17.284f, 7.261f, 16.924f, 5.172f, 14.791f, 5.172f, 12.028f, 5.172f, 10.905f, 5.576f, 9.692f, 6.25f, 8.884f,
        5.958f, 8.143f, 6.003f, 6.57f, 6.34f, 5.919f, 7.238f, 5.807f, 8.451f, 6.279f, 9.17f, 6.929f, 10.023f, 6.66f, 10.922f, 6.525f,
        12.023f, 6.525f, 13.123f, 6.525f, 14.022f, 6.66f, 14.83f, 6.907f, 15.526f, 6.278f, 16.762f, 5.807f, 17.66f, 5.919f,
        17.975f, 6.525f, 18.02f, 8.098f, 17.727f, 8.861f, 18.447f, 9.715f, 18.828f, 10.861f, 18.828f, 12.028f, 18.828f, 14.791f,
        16.739f, 16.88f, 13.73f, 17.262f, 14.493f, 17.756f, 15.01f, 18.834f, 15.01f, 20.069f, 15.01f, 20.848f, 15.01f, 21.626f,
        15.01f, 22.405f, 15.01f, 23.079f, 15.571f, 23.461f, 16.245f, 23.191f, 20.311f, 21.641f, 23.5f, 17.576f, 23.5f, 12.545f,
        23.5f, 6.188f, 18.334f, 1f, 11.978f, 1f, 5.62f, 1f, 0.5f, 6.188f, 0.5f, 12.545f, 0.5f, 17.531f, 3.667f, 21.665f,
        7.935f, 23.214f, 8.541f, 23.439f, 9.125f, 23.034f, 9.125f, 22.428f, 9.125f, 21.829f, 9.125f, 21.229f, 9.125f, 20.63f,
        8.783f, 20.773f, 8.417f, 20.849f, 8.047f, 20.854f, 6.564f, 20.854f, 5.688f, 20.046f, 5.06f, 18.541f, 4.813f, 17.934f,
        4.543f, 17.575f, 4.026f, 17.508f, 3.756f, 17.485f, 3.667f, 17.373f, 3.667f, 17.238f, 3.667f, 16.968f, 4.117f, 16.767f,
        4.565f, 16.767f, 5.217f, 16.767f, 5.778f, 17.171f, 6.362f, 18.002f, 6.812f, 18.653f, 7.283f, 18.945f, 7.845f, 18.945f,
        8.406f, 18.945f, 8.765f, 18.743f, 9.282f, 18.226f, 9.664f, 17.845f, 9.956f, 17.508f, 10.226f, 17.283f,
    ];

    private readonly string _url;
    private readonly Transition _hover;

    /// <param name="accessibleName">What screen readers announce, such as "capibawa on GitHub".</param>
    public GitHubLink(string path, string accessibleName)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.Selectable, true);
        _url = $"https://github.com/{path}";
        Size = new Size(Ui.Px(32), Ui.Px(32));
        Cursor = Cursors.Hand;
        TabStop = true;
        AccessibleName = accessibleName;
        AccessibleRole = AccessibleRole.Link;
        _hover = new Transition(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(Parent?.BackColor ?? Theme.Background);
        // Hovering tints it; only keyboard focus outlines it.
        if (_hover.Value > 0)
            Theme.FillHighlight(e.Graphics, ClientRectangle, _hover.Value);
        if (Focused && ShowFocusCues)
        {
            Theme.DrawRoundedBox(e.Graphics, new RectangleF(0.5f, 0.5f, Width - 1.5f, Height - 1.5f),
                Color.Transparent, Theme.AccentStrong, Ui.Px(Theme.SmallRadius));
        }

        var size = Ui.Px(18);
        using var mark = new GraphicsPath();
        mark.AddBeziers([.. Mark.Chunk(2).Select(point => new PointF(point[0], point[1]))]);
        using var transform = new Matrix();
        transform.Translate((Width - size) / 2f, (Height - size) / 2f);
        transform.Scale(size / 24f, size / 24f);
        mark.Transform(transform);

        // GitHub's brand rules allow the mark only in black or white, not recoloured to the theme.
        using var brush = new SolidBrush(Color.Black);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillPath(brush, mark);
    }

    protected override void OnClick(EventArgs e)
    {
        base.OnClick(e);
        Process.Start(new ProcessStartInfo(_url) { UseShellExecute = true });
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        if (e.KeyCode is Keys.Enter or Keys.Space)
            OnClick(EventArgs.Empty);
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _hover.Set(true);
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _hover.Set(false);
    }
}
