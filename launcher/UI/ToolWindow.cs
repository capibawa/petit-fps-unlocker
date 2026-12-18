using PetitFpsUnlocker.Settings;

namespace PetitFpsUnlocker.UI;

/// <summary>A fixed-size window that sizes itself to its content.</summary>
internal abstract class ToolWindow : Form
{
    protected ToolTip Tips { get; } = new();

    protected ToolWindow(string title, bool isDialog)
    {
        Text = title;
        Theme.StyleWindow(this);
        ToolTipStyle.Apply(Tips);
        AutoSize = true;
        AutoSizeMode = AutoSizeMode.GrowAndShrink;
        MaximizeBox = false;

        if (isDialog)
        {
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            MinimizeBox = false;
            ShowInTaskbar = false;
        }
        else
        {
            FormBorderStyle = FormBorderStyle.FixedSingle;
            StartPosition = FormStartPosition.CenterScreen;
        }
    }

    protected override void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        ClearFocusOnClick(this);
    }

    // Clicks on empty space or labels take focus off a field, which commits it.
    private void ClearFocusOnClick(Control parent)
    {
        parent.MouseDown += (_, _) => ActiveControl = null;
        foreach (Control control in parent.Controls)
        {
            if (control is Label or (Panel and not RoundedField))
                ClearFocusOnClick(control);
        }
    }

    // A card's bottom margin plus a button's top, so the header sits as far above either.
    private static Padding HeaderMargin => new(3, 3, 3, Ui.Px(14) + 3);

    /// <summary>The room around every window's content.</summary>
    protected static Padding WindowPadding => new(Ui.Px(14), Ui.Px(10), Ui.Px(14), Ui.Px(12));

    // The About window's width, shared so the smaller dialogs don't look cramped.
    private static int DialogWidth => Ui.Px(320);

    /// <summary>Lays out a dialog's <paramref name="rows"/> at the width and padding every dialog shares.</summary>
    protected void SetDialogContent(params Control[][] rows)
    {
        var layout = Ui.Rows(1, rows);
        layout.Padding = WindowPadding;
        layout.MinimumSize = new Size(DialogWidth, 0);
        Controls.Add(layout);
    }

    /// <summary>A large title over a muted line, wrapped to the dialog's width.</summary>
    protected static FlowLayoutPanel Header(string title, string subtitle) => Header(title, new FlushLabel
    {
        Text = subtitle,
        ForeColor = Theme.Muted,
        Margin = new Padding(0, Ui.Px(4), 0, 0),
        MaximumSize = new Size(DialogWidth - WindowPadding.Horizontal - HeaderMargin.Horizontal, 0),
    });

    /// <summary>The app's icon beside a title and a small line, like a setting's description.</summary>
    protected FlowLayoutPanel AppHeader(Icon icon, string title, string subtitle)
    {
        var size = Ui.Px(48);
        using var sized = new Icon(icon, size, size);
        var picture = new PictureBox
        {
            Image = sized.ToBitmap(),
            Size = new Size(size, size),
            SizeMode = PictureBoxSizeMode.Zoom,
            Margin = new Padding(0, 0, Ui.Px(12), 0),
        };
        FormClosed += (_, _) => picture.Image.Dispose();

        var text = Header(title, Ui.Description(subtitle));
        text.Anchor = AnchorStyles.Left;
        text.Margin = Padding.Empty;

        return new FlowLayoutPanel
        {
            AutoSize = true,
            WrapContents = false,
            Margin = HeaderMargin,
            Controls = { picture, text },
        };
    }

    private static FlowLayoutPanel Header(string title, Label subtitle) => new()
    {
        FlowDirection = FlowDirection.TopDown,
        WrapContents = false,
        AutoSize = true,
        Margin = HeaderMargin,
        Controls =
        {
            new FlushLabel { Text = title, Font = new Font(Theme.FontFamily, 14f, FontStyle.Bold), Margin = Padding.Empty },
            subtitle,
        },
    };

    /// <summary>
    /// Buttons at the bottom right, the first rightmost, spaced like chips.
    /// <paramref name="underHeader"/> drops the buttons' top margin, which the header's gap already includes.
    /// </summary>
    protected static FlowLayoutPanel ButtonRow(bool underHeader, params Control[] buttons)
    {
        var row = new FlowLayoutPanel
        {
            FlowDirection = FlowDirection.RightToLeft,
            AutoSize = true,
            WrapContents = false,
            Anchor = AnchorStyles.Right,
            Margin = new Padding(0, underHeader ? 0 : buttons[0].Margin.Top, 0, 0),
        };

        for (var i = 0; i < buttons.Length; i++)
        {
            var margin = buttons[i].Margin;
            buttons[i].Margin = margin with
            {
                Top = 0,
                Left = i == buttons.Length - 1 ? margin.Left : 0,
                Right = i == 0 ? margin.Right : Ui.Px(6),
            };
        }
        row.Controls.AddRange(buttons);
        return row;
    }

    /// <summary>Saves <paramref name="settings"/>, telling the user if that fails.</summary>
    protected void SaveSettings(AppSettings settings)
    {
        try
        {
            SettingsStore.Save(settings);
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show(this, $"Could not save settings:\n{e.Message}", Application.ProductName, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
            Tips.Dispose();
        base.Dispose(disposing);
    }
}
