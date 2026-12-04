using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// Puts a borderless input (a text box, or an editable drop-down) inside a rounded border. The field takes the
/// input's place in the layout: its anchor and margin, and its width plus the padding around it.
/// </summary>
internal sealed class RoundedField : Panel
{
    private static int VerticalPadding => Ui.Px(5);

    /// <summary>How tall a field holding a text box in <paramref name="font"/> ends up, once the text box is shown.</summary>
    public static int TextFieldHeight(Font font)
    {
        using var box = new TextBox { BorderStyle = BorderStyle.None, Font = font };
        return box.PreferredHeight + 2 * VerticalPadding;
    }

    public RoundedField(Control input)
    {
        SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
            ControlStyles.ResizeRedraw, true);

        Input = input;
        Anchor = input.Anchor;
        Margin = input.Margin;
        Padding = new Padding(Ui.Px(8), VerticalPadding, Ui.Px(6), VerticalPadding);
        Size = new Size(input.Width + Padding.Horizontal, input.Height + Padding.Vertical);

        switch (input)
        {
            case TextBoxBase box:
                box.BorderStyle = BorderStyle.None;
                break;
            case ComboBox combo:
                combo.FlatStyle = FlatStyle.Flat;
                Theme.Style(combo);
                combo.HandleCreated += (_, _) => new ComboPainter(combo);
                break;
        }

        // Added once the field has its size, so the input stretches with it.
        input.Margin = Padding.Empty;
        input.Location = new Point(Padding.Left, Padding.Top);
        input.Width = Width - Padding.Horizontal;
        input.Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right;
        Controls.Add(input);

        input.SizeChanged += (_, _) => Height = input.Height + Padding.Vertical;
        input.GotFocus += (_, _) => Invalidate();
        input.LostFocus += (_, _) => Invalidate();
        UpdateColors();
    }

    public Control Input { get; }

    /// <summary>Shows <paramref name="text"/> over the input and the border around it.</summary>
    public void SetToolTip(ToolTip tips, string text)
    {
        tips.SetToolTip(this, text);
        tips.SetToolTip(Input, text);
    }

    protected override void OnEnabledChanged(EventArgs e)
    {
        base.OnEnabledChanged(e);
        UpdateColors();
    }

    // Clicks on the padding still go to the input.
    protected override void OnMouseDown(MouseEventArgs e)
    {
        base.OnMouseDown(e);
        Input.Focus();
    }

    protected override void OnPaint(PaintEventArgs e) =>
        Theme.PaintRoundedBox(e.Graphics, this, BackColor, Input.ContainsFocus ? Theme.AccentStrong : Theme.Border, Ui.Px(Theme.Radius));

    private void UpdateColors()
    {
        BackColor = Input.BackColor = Enabled ? Theme.Surface : Theme.DisabledSurface;
        Input.ForeColor = Enabled ? Theme.Text : Theme.Muted;
        Invalidate();
    }

    /// <summary>
    /// Paints an editable drop-down's background and a soft chevron around its text box, which paints itself.
    /// The flat style would draw the arrow as a grey block, and repaint it on every hover.
    /// </summary>
    private sealed class ComboPainter : NativeWindow
    {
        private const int WM_PAINT = 0x000F;
        private const int WM_NCDESTROY = 0x0082;

        private readonly ComboBox _combo;

        public ComboPainter(ComboBox combo)
        {
            _combo = combo;
            AssignHandle(combo.Handle);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_PAINT)
            {
                Paint();
                return;
            }

            base.WndProc(ref m);
            if (m.Msg == WM_NCDESTROY)
                ReleaseHandle();
        }

        private void Paint()
        {
            var hdc = NativeMethods.BeginPaint(Handle, out var paint);
            try
            {
                var bounds = new Rectangle(Point.Empty, _combo.ClientSize);
                var info = new NativeMethods.COMBOBOXINFO { cbSize = Marshal.SizeOf<NativeMethods.COMBOBOXINFO>() };
                NativeMethods.GetComboBoxInfo(Handle, ref info);
                var arrow = info.rcButton.ToRectangle();

                using var buffer = BufferedGraphicsManager.Current.Allocate(hdc, bounds);
                var graphics = buffer.Graphics;
                graphics.Clear(_combo.BackColor);

                var center = new PointF(arrow.X + arrow.Width / 2f, arrow.Y + arrow.Height / 2f);
                var half = Ui.Px(4);
                graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var pen = new Pen(_combo.Enabled ? Theme.Muted : Theme.Border, Ui.Px(2)) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round })
                {
                    graphics.DrawLines(pen, [
                        new PointF(center.X - half, center.Y - half / 2f),
                        new PointF(center.X, center.Y + half / 2f),
                        new PointF(center.X + half, center.Y - half / 2f),
                    ]);
                }

                // The text box is a child window: leave its area for it to paint.
                using var screen = Graphics.FromHdc(hdc);
                screen.ExcludeClip(info.rcItem.ToRectangle());
                buffer.Render(screen);
            }
            finally
            {
                NativeMethods.EndPaint(Handle, paint);
            }
        }
    }
}
