using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// Gives a pop-up smooth rounded corners and no shadow. Windows only rounds a window smoothly by giving it a shadow too,
/// so the pop-up is drawn into an image with see-through corners, which Windows shows in its place.
/// </summary>
internal sealed class SmoothPopup
{
    private readonly Control _popup;
    private readonly float _radius;
    private byte _opacity = 255;
    private bool _shown;
    private bool _queued;
    private bool _drawing;

    public SmoothPopup(Control popup, float radius)
    {
        _popup = popup;
        _radius = radius;
        Watch(popup);
        popup.SizeChanged += (_, _) => Redraw();
        popup.VisibleChanged += (_, _) =>
        {
            _shown = false;
            if (popup.Visible)
                Draw();
        };
    }

    /// <summary>How opaque the whole pop-up is, for fading it.</summary>
    public float Opacity
    {
        set
        {
            _opacity = (byte)Math.Round(255 * Math.Clamp(value, 0, 1));
            if (_shown)
                NativeMethods.FadeLayered(_popup.Handle, _opacity);
        }
    }

    /// <summary>Shows <paramref name="content"/> as <paramref name="hwnd"/>'s window, cut to rounded corners.</summary>
    public static void Show(nint hwnd, Bitmap content, float radius, byte opacity = 255)
    {
        using var shaped = new Bitmap(content.Width, content.Height, PixelFormat.Format32bppArgb);
        using (var graphics = Graphics.FromImage(shaped))
        using (var outline = Theme.RoundedRectangle(new RectangleF(0, 0, content.Width, content.Height), radius))
        using (var brush = new TextureBrush(content))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.FillPath(brush, outline);
        }
        NativeMethods.ShowLayered(hwnd, shaped, opacity);
    }

    // Redrawn whenever it or a child paints. Menus don't raise Paint, so this listens for WM_PAINT.
    private void Watch(Control control)
    {
        if (control.IsHandleCreated)
            new PaintHook(control.Handle, Redraw);
        control.HandleCreated += (_, _) => new PaintHook(control.Handle, Redraw);
        control.ControlAdded += (_, e) => Watch(e.Control!);
        foreach (Control child in control.Controls)
            Watch(child);
    }

    // Once, after the paints that asked for it.
    private void Redraw()
    {
        if (_drawing || _queued || !_popup.IsHandleCreated || !_popup.Visible)
            return;

        _queued = true;
        _popup.BeginInvoke(() =>
        {
            _queued = false;
            Draw();
        });
    }

    private void Draw()
    {
        if (_popup.IsDisposed || !_popup.Visible || _popup.Width <= 0 || _popup.Height <= 0)
            return;

        _drawing = true;
        try
        {
            // Opaque, as GDI's drawing comes out see-through in an image with an alpha channel.
            using var content = new Bitmap(_popup.Width, _popup.Height, PixelFormat.Format32bppRgb);
            _popup.DrawToBitmap(content, new Rectangle(Point.Empty, content.Size));
            Show(_popup.Handle, content, _radius, _opacity);
            _shown = true;
        }
        finally
        {
            _drawing = false;
        }
    }

    private sealed class PaintHook : NativeWindow
    {
        private const int WM_PAINT = 0x000F;
        private readonly Action _painted;

        public PaintHook(nint hwnd, Action painted)
        {
            _painted = painted;
            AssignHandle(hwnd);
        }

        protected override void WndProc(ref Message m)
        {
            base.WndProc(ref m);
            if (m.Msg == WM_PAINT)
                _painted();
        }
    }
}
