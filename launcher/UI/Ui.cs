namespace PetitFpsUnlocker.UI;

/// <summary>Small factories that keep the form code declarative: each control is created already wired to its setting.</summary>
internal static class Ui
{
    private static readonly float DpiScale = SystemDpi() / 96f;

    /// <summary>Converts a size designed at 96 DPI (100%) to pixels on this display.</summary>
    public static int Px(int logical) => (int)Math.Round(logical * DpiScale);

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
            grid.RowStyles.Add(new RowStyle(SizeType.AutoSize));
        grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        for (var row = 0; row < rows.Length; row++)
        {
            var cells = rows[row];
            for (var column = 0; column < cells.Length; column++)
            {
                grid.Controls.Add(cells[column], column, row);
                if (column == cells.Length - 1)
                    grid.SetColumnSpan(cells[column], columns - column);
            }
        }

        return grid;
    }

    public static Label Label(string text) => new FlushLabel
    {
        Text = text,
        Anchor = AnchorStyles.Left,
        Margin = new Padding(3, Px(6), 3, Px(3)),
    };

    /// <summary>A greyed-out label for headings and hints.</summary>
    public static Label Note(string text)
    {
        var label = Label(text);
        label.ForeColor = Theme.Muted;
        return label;
    }

    public static CheckBox Check(string text, bool value, Action<bool> onChange, ToolTip? tips = null, string? tip = null)
    {
        var check = new CheckBox { Text = text, Checked = value, AutoSize = true, Anchor = AnchorStyles.Left };
        check.CheckedChanged += (_, _) => onChange(check.Checked);
        tips?.SetToolTip(check, tip);
        return check;
    }

    public static NumericUpDown Number(int value, int min, int max, Action<int> onChange)
    {
        var number = new NumericUpDown { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), Width = Px(80), Anchor = AnchorStyles.Left };
        number.ValueChanged += (_, _) => onChange((int)number.Value);
        return number;
    }

    public static TextBox TextInput(string value, Action<string> onChange)
    {
        var box = new TextBox { Text = value, Width = Px(220), Anchor = AnchorStyles.Left | AnchorStyles.Right };
        box.TextChanged += (_, _) => onChange(box.Text);
        return box;
    }

    /// <summary>A drop-down over an enum, showing a readable label for each value.</summary>
    public static ComboBox Choice<T>(T value, IReadOnlyDictionary<T, string> labels, Action<T> onChange) where T : struct, Enum
    {
        var options = labels.Select(pair => new Option<T>(pair.Key, pair.Value)).ToArray();
        var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = Px(170), Anchor = AnchorStyles.Left | AnchorStyles.Right };
        combo.Items.AddRange(options);
        combo.SelectedItem = options.FirstOrDefault(option => option.Value.Equals(value)) ?? options[0];
        combo.SelectedIndexChanged += (_, _) => onChange(((Option<T>)combo.SelectedItem!).Value);
        return combo;
    }

    public static Button Button(string text, Action onClick)
    {
        var button = new Button { Text = text, AutoSize = true, Anchor = AnchorStyles.Right };
        button.Click += (_, _) => onClick();
        return button;
    }

    public static ToolStripMenuItem MenuItem(string text, Action onClick) => new(text, null, (_, _) => onClick());

    /// <summary>A top-level menu. Its items have no icons, so it drops the empty icon column on their left.</summary>
    public static ToolStripMenuItem Menu(string text, params ToolStripItem[] items)
    {
        var menu = new ToolStripMenuItem(text);
        ((ToolStripDropDownMenu)menu.DropDown).ShowImageMargin = false;
        menu.DropDownItems.AddRange(items);
        return menu;
    }

    /// <summary>A right-click menu, without the empty icon column.</summary>
    public static ContextMenuStrip ContextMenu(params ToolStripItem[] items)
    {
        var menu = new ContextMenuStrip { ShowImageMargin = false };
        menu.Items.AddRange(items);
        return menu;
    }

    private static float SystemDpi()
    {
        using var screen = Graphics.FromHwnd(0);
        return screen.DpiX;
    }

    private sealed record Option<T>(T Value, string Label)
    {
        public override string ToString() => Label;
    }
}
