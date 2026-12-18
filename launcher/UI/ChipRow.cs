namespace PetitFpsUnlocker.UI;

/// <summary>
/// A row of chips from <see cref="Ui.Chip"/> with one selected: a filled pill, drawn across the row, that slides to the
/// chip chosen and takes on its width as it goes.
/// </summary>
internal sealed class ChipRow : FlowLayoutPanel
{
    private readonly Transition _glide;
    private RoundedButton? _selected;
    // Where the pill set off from, in this row's coordinates.
    private RectangleF _from;

    public ChipRow()
    {
        AutoSize = true;
        WrapContents = false;
        DoubleBuffered = true;
        _glide = new Transition(this, 250, _ => Invalidate(true), Easing.OutFluid);
    }

    /// <summary>Glides the pill to <paramref name="chip"/>, or takes it away for none.</summary>
    public void Select(RoundedButton? chip)
    {
        if (chip == _selected)
            return;

        // From wherever the pill is, so a second click mid-glide turns it around smoothly. With nothing selected
        // before, it appears in place.
        if (_selected is not null)
            _from = Pill;
        else if (chip is not null)
            _from = chip.Bounds;
        _selected = chip;
        _glide.Replay();
    }

    /// <summary>
    /// Draws the part of the pill that falls on <paramref name="target"/>, this row or one of its chips, which draws it
    /// over its own outline.
    /// </summary>
    public void PaintSelection(Graphics graphics, Control target)
    {
        if (_selected is null)
            return;

        var pill = Pill;
        if (target != this)
            pill.Offset(-target.Left, -target.Top);
        if (pill.Right < 0 || pill.Left > target.Width)
            return;

        Theme.DrawRoundedBox(graphics, new RectangleF(pill.X + 0.5f, pill.Y + 0.5f, pill.Width - 1.5f, pill.Height - 1.5f),
            _selected.StateColor(Theme.Accent, Theme.AccentHover, Theme.AccentPressed), Theme.Accent, pill.Height / 2f);
    }

    /// <summary>The text colour for <paramref name="chip"/>, by how much of it the pill covers.</summary>
    public Color TextColor(RoundedButton chip)
    {
        if (_selected is null)
            return Theme.Text;

        var covered = RectangleF.Intersect(Pill, chip.Bounds).Width / chip.Width;
        return Transition.Blend(Theme.Text, Theme.AccentText, covered);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        PaintSelection(e.Graphics, this);
    }

    private RectangleF Pill
    {
        get
        {
            RectangleF to = _selected!.Bounds;
            return RectangleF.FromLTRB(Lerp(_from.Left, to.Left, _glide.Value), to.Top, Lerp(_from.Right, to.Right, _glide.Value), to.Bottom);
        }
    }

    private static float Lerp(float from, float to, float amount) => from + (to - from) * amount;
}
