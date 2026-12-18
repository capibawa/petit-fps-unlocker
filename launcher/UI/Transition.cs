using System.Diagnostics;
using PetitFpsUnlocker.Interop;

namespace PetitFpsUnlocker.UI;

/// <summary>
/// A value that eases between 0 and 1, repainting its control at each step, or handing the value to <c>onChange</c>.
/// It jumps straight there while the control is off screen, or when Windows' animation effects are off.
/// </summary>
internal sealed class Transition
{
    private readonly Control _owner;
    private readonly int _durationMs;
    private readonly Action<float>? _onChange;
    private readonly Easing _easing;
    private float _from;
    private float _to;
    private long _start;

    public Transition(Control owner, int durationMs = 150, Action<float>? onChange = null, Easing? easing = null)
    {
        _owner = owner;
        _durationMs = durationMs;
        _onChange = onChange;
        _easing = easing ?? Easing.Smooth;
        owner.Disposed += (_, _) => FrameClock.Stop(this);
    }

    /// <summary>One that eases towards 1 while the mouse is over <paramref name="control"/>.</summary>
    public static Transition Hover(Control control)
    {
        var hover = new Transition(control);
        control.MouseEnter += (_, _) => hover.Set(true);
        control.MouseLeave += (_, _) => hover.Set(false);
        return hover;
    }

    public float Value { get; private set; }

    /// <summary>The colour <see cref="Value"/> of the way from <paramref name="from"/> to <paramref name="to"/>.</summary>
    public Color Between(Color from, Color to) => Blend(from, to, Value);

    public static Color Blend(Color from, Color to, float amount) => Color.FromArgb(
        (int)Math.Round(from.A + (to.A - from.A) * amount),
        (int)Math.Round(from.R + (to.R - from.R) * amount),
        (int)Math.Round(from.G + (to.G - from.G) * amount),
        (int)Math.Round(from.B + (to.B - from.B) * amount));

    /// <summary>Eases towards 1 when <paramref name="on"/>, otherwise towards 0.</summary>
    public void Set(bool on)
    {
        float to = on ? 1 : 0;
        if (to == _to)
            return;

        _to = to;
        _from = Value;
        if (_from != to && _owner.IsHandleCreated && _owner.Visible && NativeMethods.AnimationsEnabled)
        {
            _start = Stopwatch.GetTimestamp();
            FrameClock.Start(this);
        }
        else
        {
            Jump(on);
        }
    }

    /// <summary>Goes straight to 1 when <paramref name="on"/>, otherwise to 0.</summary>
    public void Jump(bool on)
    {
        FrameClock.Stop(this);
        _from = _to = Value = on ? 1 : 0;
        Changed();
    }

    /// <summary>Runs from 0 to 1 again, for an effect that plays once each time.</summary>
    public void Replay()
    {
        Jump(false);
        Set(true);
    }

    internal void Step()
    {
        // A reversal partway through only has that part of the way to go back, so it takes that part of the time.
        var progress = Math.Min(1f, (float)Stopwatch.GetElapsedTime(_start).TotalMilliseconds / (_durationMs * Math.Abs(_to - _from)));
        Value = _from + (_to - _from) * _easing.At(progress);
        if (progress >= 1)
            FrameClock.Stop(this);
        Changed();
    }

    private void Changed()
    {
        if (_onChange is null)
            _owner.Invalidate();
        else
            _onChange(Value);
    }
}

/// <summary>
/// Steps every running <see cref="Transition"/> once per frame the desktop composes, so motion keeps pace with the
/// display at any refresh rate, as a WinForms timer can't.
/// </summary>
internal static class FrameClock
{
    // Touched only on the UI thread.
    private static readonly List<Transition> Running = [];
    private static SynchronizationContext? _ui;
    private static Thread? _thread;

    // Shared with the clock's thread.
    private static readonly AutoResetEvent Wake = new(false);
    private static volatile bool _active;
    private static int _tickQueued;

    public static void Start(Transition transition)
    {
        if (!Running.Contains(transition))
            Running.Add(transition);
        _ui ??= SynchronizationContext.Current;
        _active = true;
        if (_thread is null)
        {
            _thread = new Thread(Run) { IsBackground = true, Name = "Frame clock" };
            _thread.Start();
        }
        Wake.Set();
    }

    public static void Stop(Transition transition)
    {
        Running.Remove(transition);
        if (Running.Count == 0)
            _active = false;
    }

    private static void Run()
    {
        while (true)
        {
            if (!_active)
                Wake.WaitOne();
            if (NativeMethods.DwmFlush() < 0)
                Thread.Sleep(16);
            // One step queued at a time, so a busy UI thread skips frames rather than falling behind.
            if (Interlocked.Exchange(ref _tickQueued, 1) == 0)
                _ui?.Post(_ => Tick(), null);
        }
    }

    private static void Tick()
    {
        _tickQueued = 0;
        // A step can stop another transition, which then mustn't take its turn.
        foreach (var transition in Running.ToArray())
        {
            if (Running.Contains(transition))
                transition.Step();
        }
    }
}

/// <summary>A cubic Bézier timing curve, as in CSS: how far along a transition is at each point in its time.</summary>
internal sealed record Easing(float X1, float Y1, float X2, float Y2)
{
    /// <summary>CSS's "ease", for colours and fades: a gentle start, quick middle and long settle.</summary>
    public static readonly Easing Smooth = new(0.25f, 0.1f, 0.25f, 1f);

    /// <summary>CSS's "ease-out": quick to react, then slowing.</summary>
    public static readonly Easing Out = new(0f, 0f, 0.2f, 1f);

    /// <summary>For things that move: off quickly, then a long, soft landing.</summary>
    public static readonly Easing OutFluid = new(0.32f, 0.72f, 0f, 1f);

    /// <summary>An even pace throughout.</summary>
    public static readonly Easing Linear = new(0f, 0f, 1f, 1f);

    public float At(float progress)
    {
        static float Bezier(float t, float p1, float p2) => 3 * (1 - t) * (1 - t) * t * p1 + 3 * (1 - t) * t * t * p2 + t * t * t;

        // The point on the curve at this much of the time; its x rises steadily with t, so halving finds it.
        float low = 0, high = 1, t = progress;
        for (var step = 0; step < 20; step++)
        {
            t = (low + high) / 2;
            if (Bezier(t, X1, X2) < progress)
                low = t;
            else
                high = t;
        }
        return Bezier(t, Y1, Y2);
    }
}
