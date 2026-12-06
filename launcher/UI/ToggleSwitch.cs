using System.Drawing.Drawing2D;

namespace PetitFpsUnlocker.UI;

/// <summary>An on/off switch: a pill-shaped track with a knob that sits right when on.</summary>
internal sealed class ToggleSwitch : CheckBox
{
    private readonly Transition _slide;
    private readonly Transition _color;
    private readonly Transition _hover;

    public ToggleSwitch()
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);
        Size = new Size(Ui.Px(40), Ui.Px(22));
        Cursor = Cursors.Hand;
        _slide = new Transition(this, 300, easing: Easing.OutFluid);
        _color = new Transition(this, 250);
        _hover = new Transition(this);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        // Hovering darkens the track while off and lightens it while on; only keyboard focus outlines it.
        var off = _hover.Between(Theme.Border, Theme.TrackHover);
        var on = _hover.Between(Theme.Primary, Theme.PrimaryHover);
        var track = Enabled ? Transition.Blend(off, on, _color.Value) : Theme.DisabledSurface;
        var border = !Enabled ? Theme.Border : Focused && ShowFocusCues ? Theme.AccentStrong : track;
        Theme.PaintRoundedBox(e.Graphics, this, track, border, Height / 2f);
        var knob = Enabled ? Theme.Surface : Theme.Border;

        var inset = Ui.Px(4);
        var diameter = Height - 2 * inset - 1;
        var x = inset + (Width - 2 * inset - diameter - 1) * _slide.Value;
        using var brush = new SolidBrush(knob);
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        e.Graphics.FillEllipse(brush, x, inset, diameter, diameter);
    }

    protected override void OnCheckedChanged(EventArgs e)
    {
        base.OnCheckedChanged(e);
        _slide.Set(Checked);
        _color.Set(Checked);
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
