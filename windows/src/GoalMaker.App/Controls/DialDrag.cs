using System.Diagnostics;
using System.Windows;
using GoalMaker.App.ViewModels;

namespace GoalMaker.App.Controls;

/// <summary>A press on the ring until it is let go: on a block, on a tray task or on the hand.</summary>
public sealed class DialDrag(DialTaskViewModel? item, int edge, bool fromTray, Point down)
{
    private readonly Queue<(double Radius, double At)> samples = new();

    public DialTaskViewModel? Item { get; } = item;

    /// <summary>-1 the start is dragged, 1 the end, 0 the whole block.</summary>
    public int Edge { get; } = edge;

    public bool FromTray { get; } = fromTray;

    public Point Down { get; } = down;

    public bool IsHand { get; init; }

    public Stopwatch Clock { get; } = Stopwatch.StartNew();

    public bool Moved { get; set; }

    public bool OverTray { get; set; }

    public bool OnRing { get; set; }

    public int Start { get; set; }

    public int Length { get; set; }

    public double GrabRadius { get; set; }

    public double LastAngle { get; set; }

    /// <summary>How many minutes the pointer has gone round since the press.</summary>
    public double Turned { get; set; }

    /// <summary>Outward speed over the last moment, in ring units per millisecond.</summary>
    public double Speed { get; private set; }

    public void Track(double radius, double at)
    {
        samples.Enqueue((radius, at));
        while (samples.Count > 1 && at - samples.Peek().At > 90)
        {
            samples.Dequeue();
        }

        var first = samples.Peek();
        Speed = at - first.At > 8 ? (radius - first.Radius) / (at - first.At) : 0;
    }
}
