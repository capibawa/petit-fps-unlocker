using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>An on/off switch: a pill-shaped track with a knob that sits right when on.</summary>
internal sealed class ToggleSwitch : CheckBox
{
    private bool _isHovered;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        Size = new Size(Ui.Px(40), Ui.Px(22));
        Cursor = Cursors.Hand;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var highlighted = _isHovered || Focused && ShowFocusCues;
        var (track, border, knob) = (Enabled, Checked) switch
        {
            (true, true) => (highlighted ? Theme.PrimaryHover : Theme.Primary, highlighted ? Theme.AccentStrong : Theme.Primary, Theme.Surface),
            (true, false) => (Theme.Border, highlighted ? Theme.AccentStrong : Theme.Border, Theme.Surface),
            (false, _) => (Theme.DisabledSurface, Theme.Border, Theme.Border),
        };
        Theme.PaintRoundedBox(e.Graphics, this, track, border, Height / 2f);

        var inset = Ui.Px(4);
        var diameter = Height - 2 * inset - 1;
        var x = Checked ? Width - inset - diameter - 1 : inset;
        using var brush = new SolidBrush(knob);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(brush, x, inset, diameter, diameter);
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _isHovered = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _isHovered = false;
        Invalidate();
    }
}
