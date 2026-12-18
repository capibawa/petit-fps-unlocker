namespace PetitFpsUnlocker.UI;

/// <summary>Small factories that keep the form code declarative: each control is created already wired to its setting.</summary>
internal static class Ui
{
    private static readonly float DpiScale = SystemDpi() / 96f;

    /// <summary>Converts a size designed at 96 DPI (100%) to pixels on this display.</summary>
    public static int Px(int logical) => (int)Math.Round(logical * DpiScale);

    /// <summary>The width of drop-downs and text fields, so they line up.</summary>
    public static int ChoiceWidth => Px(190);

    /// <summary>The height of buttons, chips and fields, so they line up in a row.</summary>
    public static int ControlHeight => Px(32);

    /// <summary>
    /// Lays out <paramref name="rows"/> top to bottom in a grid that sizes itself to its content.
    /// A row with fewer cells than <paramref name="columns"/> stretches its last cell across the rest.
    /// </summary>
    public static TableLayoutPanel Rows(int columns, params Control[][] rows)
    {
        var grid = new TableLayoutPanel
        {
            ColumnCount = columns,
            RowCount = rows.Length + 1,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            Dock = DockStyle.Fill,
            Padding = new Padding(Px(8)),
        };

        for (var column = 0; column < columns; column++)
            grid.ColumnStyles.Add(new ColumnStyle(column == columns - 1 ? SizeType.Percent : SizeType.AutoSize, 100));

        // Rows take their content's height; a trailing empty row soaks up any extra space.
        for (var row = 0; row < rows.Length; row++)
        {
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var cells = rows[row];
            for (var column = 0; column < cells.Length; column++)
            {
                grid.Controls.Add(cells[column], column, row);
                if (column == cells.Length - 1)
                    grid.SetColumnSpan(cells[column], columns - column);
            }
        }
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        return grid;
    }

    public static Label Label(string text) => new FlushLabel
    {
        Text = text,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, Px(6), 3, Px(3)),
    };

    /// <summary>A softer label for headings and hints.</summary>
    public static Label Note(string text)
    {
        var label = Label(text);
        label.ForeColor = Theme.Muted;
        return label;
    }

    /// <summary>
    /// <paramref name="path"/>, shortened to fit <paramref name="maxWidth"/> by replacing its middle with an ellipsis,
    /// keeping as much of the end as fits. The folders after the root give way first, then the root itself.
    /// </summary>
    public static string CompactPath(string path, Font font, int maxWidth)
    {
        var root = Path.GetPathRoot(path) ?? "";
        var parts = path[root.Length..].Split(Path.DirectorySeparatorChar, StringSplitOptions.RemoveEmptyEntries);
        string Tail(int skip) => string.Join(Path.DirectorySeparatorChar, parts[skip..]);

        string[] candidates =
        [
            path,
            .. Enumerable.Range(1, Math.Max(0, parts.Length - 1)).Select(skip => Path.Join(root, "…", Tail(skip))),
            .. Enumerable.Range(0, parts.Length).Select(skip => Path.Join("…", Tail(skip))),
        ];
        return candidates.FirstOrDefault(text =>
            TextRenderer.MeasureText(text, font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width <= maxWidth)
            ?? candidates[^1];
    }

    /// <summary>A section heading above a <see cref="SettingsCard"/>.</summary>
    public static Label Heading(string text) => new FlushLabel
    {
        Text = text,
        Font = Theme.SemiBoldFont,
        ForeColor = Theme.Muted,
        Margin = new Padding(3, Px(4), 3, Px(6)),
    };

    /// <summary>The muted line under a setting's title in a <see cref="SettingsCard"/>.</summary>
    public static Label Description(string text) => new FlushLabel
    {
        Text = text,
        Font = Theme.SmallFont,
        ForeColor = Theme.Muted,
        Margin = new Padding(0, Px(2), 0, 0),
    };

    public static ToggleSwitch Toggle(bool value, Action<bool> onChange)
    {
        var toggle = new ToggleSwitch { Checked = value };
        toggle.CheckedChanged += (_, _) => onChange(toggle.Checked);
        return toggle;
    }

    public static CheckBox Check(string text, bool value, Action<bool> onChange, ToolTip? tips = null, string? tip = null)
    {
        var check = new RoundedCheckBox { Text = text, Checked = value, Anchor = AnchorStyles.Left };
        check.CheckedChanged += (_, _) => onChange(check.Checked);
        tips?.SetToolTip(check, tip);
        return check;
    }

    public static NumberInput Number(int value, int min, int max, Action<int> onChange)
    {
        var number = new NumberInput(min, max, value, Control.DefaultFont, Px(52));
        number.ValueCommitted += onChange;
        return number;
    }

    public static RoundedField TextInput(string value, Action<string> onChange)
    {
        var box = new TextBox { Text = value, Width = ChoiceWidth - RoundedField.HorizontalPadding, Anchor = AnchorStyles.Left | AnchorStyles.Right };
        box.TextChanged += (_, _) => onChange(box.Text);
        return new RoundedField(box);
    }

    /// <summary>A drop-down over an enum, listing <paramref name="options"/> in order, each by a readable label.</summary>
    public static ChoiceBox Choice<T>(T value, IReadOnlyList<(T Value, string Label)> options, Action<T> onChange) where T : struct, Enum
    {
        var values = options.Select(option => option.Value).ToArray();
        var choice = new ChoiceBox([.. options.Select(option => option.Label)], Math.Max(0, Array.IndexOf(values, value)))
        {
            Width = ChoiceWidth,
            Anchor = AnchorStyles.Left | AnchorStyles.Right,
        };
        choice.SelectedIndexChanged += index => onChange(values[index]);
        return choice;
    }

    public static RoundedButton Button(string text, Action onClick)
    {
        var button = new RoundedButton { Text = text, AutoSize = true, Anchor = AnchorStyles.Right };
        button.Click += (_, _) => onClick();
        return button;
    }

    /// <summary>A pill-shaped choice, for a <see cref="ChipRow"/>, which shows the one selected.</summary>
    public static RoundedButton Chip(string text, Action onClick)
    {
        var chip = new RoundedButton
        {
            Text = text,
            AutoSize = true,
            Pill = true,
            Padding = new Padding(Px(8), 0, Px(8), 0),
            MinimumSize = new Size(Px(54), ControlHeight),
            Margin = new Padding(0, 0, Px(6), 0),
        };
        chip.Click += (_, _) => onClick();
        return chip;
    }

    public static ToolStripMenuItem MenuItem(string text, Action onClick) => new(text, null, (_, _) => onClick());

    /// <summary>A top-level menu, without the empty icon column.</summary>
    public static ToolStripMenuItem Menu(string text, params ToolStripItem[] items)
    {
        var menu = new ToolStripMenuItem(text);
        MenuStyle.StyleBarItem(menu);
        ((ToolStripDropDownMenu)menu.DropDown).ShowImageMargin = false;
        MenuStyle.Apply(menu.DropDown);
        menu.DropDownItems.AddRange(items);
        return menu;
    }

    /// <summary>A right-click menu, without the empty icon column.</summary>
    public static ContextMenuStrip ContextMenu(params ToolStripItem[] items) => NewContextMenu(animate: true, items);

    /// <summary>The tray icon's menu: a <see cref="ContextMenu"/> that appears at once, as other tray menus do.</summary>
    public static ContextMenuStrip TrayMenu(params ToolStripItem[] items) => NewContextMenu(animate: false, items);

    private static ContextMenuStrip NewContextMenu(bool animate, ToolStripItem[] items)
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false };
        MenuStyle.Apply(menu, animate);
        menu.Items.AddRange(items);
        return menu;
    }

    private static float SystemDpi()
    {
        using var screen = Graphics.FromHwnd(0);
        return screen.DpiX;
    }
}
