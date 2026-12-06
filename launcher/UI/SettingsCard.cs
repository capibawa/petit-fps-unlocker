namespace PetitFpsUnlocker.UI;

/// <summary>A rounded card of setting rows: a title and description on the left, its control on the right.</summary>
internal sealed class SettingsCard : TableLayoutPanel
{
    private readonly Font? _titleFont;

    /// <param name="titleFont">The font of each row's title, when not the window's.</param>
    public SettingsCard(Font? titleFont = null)
    {
        _titleFont = titleFont;
        ColumnCount = 2;
        ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        Anchor = AnchorStyles.Left | AnchorStyles.Right;
        BackColor = Theme.Surface;
        DoubleBuffered = true;
        Padding = new Padding(Ui.Px(16), 0, Ui.Px(14), 0);
        Margin = new Padding(3, 0, 3, Ui.Px(14));
    }

    public SettingsCard Add(string title, Control control) => Add(title, (Label?)null, control);

    public SettingsCard Add(string title, string description, Control control) => Add(title, Ui.Description(description), control);

    public SettingsCard Add(string title, Label? description, Control control)
    {
        var text = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(0, Ui.Px(11), Ui.Px(20), Ui.Px(11)),
            Controls = { new FlushLabel { Text = title, Font = _titleFont, Margin = Padding.Empty } },
        };
        if (description is not null)
            text.Controls.Add(description);

        // Like a check box's label, the text toggles its switch.
        if ((control as ToggleSwitch ?? control.Controls.OfType<ToggleSwitch>().FirstOrDefault()) is { } toggle)
        {
            foreach (var part in text.Controls.Cast<Control>().Append(text))
            {
                part.Cursor = Cursors.Hand;
                part.Click += (_, _) =>
                {
                    if (toggle.Enabled)
                        toggle.Checked = !toggle.Checked;
                };
            }
        }

        control.Anchor = AnchorStyles.Right;
        control.Margin = new Padding(0, Ui.Px(8), 0, Ui.Px(8));

        RowStyles.Add(new RowStyle(SizeType.AutoSize));
        Controls.Add(text, 0, RowCount);
        Controls.Add(control, 1, RowCount);
        RowCount++;
        return this;
    }

    // The rounded box, with a divider between rows.
    protected override void OnPaint(PaintEventArgs e)
    {
        Theme.PaintRoundedBox(e.Graphics, this, Theme.Surface, Theme.Border, Ui.Px(Theme.Radius));

        using var pen = new Pen(Theme.Border);
        var y = Padding.Top;
        var heights = GetRowHeights();
        for (var row = 0; row < heights.Length - 1; row++)
        {
            y += heights[row];
            e.Graphics.DrawLine(pen, Padding.Left, y, Width - Padding.Right, y);
        }
    }
}
