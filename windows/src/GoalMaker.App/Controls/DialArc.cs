using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using GoalMaker.App.ViewModels;

namespace GoalMaker.App.Controls;

/// <summary>
/// One block on the ring with its callout. It fills the ring's canvas and only what it draws takes the
/// mouse; it takes the keyboard, and screen readers hear its task and times.
/// </summary>
public sealed class DialArc : FrameworkElement
{
    public static readonly DependencyProperty ShownStartProperty = DependencyProperty.Register(
        nameof(ShownStart), typeof(double), typeof(DialArc), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty ShownLengthProperty = DependencyProperty.Register(
        nameof(ShownLength), typeof(double), typeof(DialArc), new FrameworkPropertyMetadata(0.0, FrameworkPropertyMetadataOptions.AffectsRender));

    private static readonly Duration Spring = new(TimeSpan.FromMilliseconds(260));

    public DialArc(DialTaskViewModel item)
    {
        Item = item;
        Focusable = true;
        FocusVisualStyle = null;
        Cursor = Cursors.Hand;
    }

    public DialTaskViewModel Item { get; set; }

    public double ShownStart
    {
        get => (double)GetValue(ShownStartProperty);
        set => SetValue(ShownStartProperty, value);
    }

    public double ShownLength
    {
        get => (double)GetValue(ShownLengthProperty);
        set => SetValue(ShownLengthProperty, value);
    }

    public Point Centre { get; set; }

    /// <summary>Where the callout sits, or null when the ring is too narrow for callouts.</summary>
    public Point? Callout { get; set; }

    /// <summary>A line under the callout while something is about to happen ("Let go: tomorrow").</summary>
    public string? Hint { get; set; }

    /// <summary>How far a hold has come, 0 to 1.</summary>
    public double Held { get; set; }

    public bool IsLeaving { get; set; }

    public bool IsHandled { get; set; }

    private (double Inner, double Outer) Band
    {
        get
        {
            var width = (384.0 - 300) / Math.Max(1, Item.Lanes);
            var inner = 300 + (Item.Lane * width);
            return (inner, inner + width - (Item.Lanes > 1 ? 2 : 0));
        }
    }

    /// <summary>Springs to the time, or jumps there when motion is reduced or the pointer is on the block.</summary>
    public void MoveTo(double start, double length, bool jump)
    {
        Slide(ShownStartProperty, start, jump);
        Slide(ShownLengthProperty, length, jump);
        InvalidateVisual();
    }

    protected override AutomationPeer OnCreateAutomationPeer() => new DialArcPeer(this);

    protected override void OnGotKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnGotKeyboardFocus(e);
        InvalidateVisual();
    }

    protected override void OnLostKeyboardFocus(KeyboardFocusChangedEventArgs e)
    {
        base.OnLostKeyboardFocus(e);
        InvalidateVisual();
    }

    protected override void OnMouseEnter(MouseEventArgs e)
    {
        base.OnMouseEnter(e);
        InvalidateVisual();
    }

    protected override void OnMouseLeave(MouseEventArgs e)
    {
        base.OnMouseLeave(e);
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext context)
    {
        var accent = DialGeometry.Brush(this, "GM.AccentBrush");
        var text = DialGeometry.Brush(this, "GM.TextBrush");
        var muted = DialGeometry.Brush(this, "GM.TextMutedBrush");
        var colour = Item.Colour ?? accent;
        var (inner, outer) = Band;
        var from = ShownStart;
        var to = ShownStart + ShownLength;
        var shape = DialGeometry.Sector(Centre, inner, outer, from, to);
        var near = IsKeyboardFocused || IsMouseOver || IsHandled;
        var fill = DialGeometry.Faded(colour, IsLeaving ? 0.08 : Item.IsDone ? 0.16 : near ? 0.62 : 0.46);
        var edge = new Pen(colour, Item.IsTop ? 4 : 2) { LineJoin = PenLineJoin.Round };
        if (IsLeaving || Item.IsDone)
        {
            edge.DashStyle = DashStyles.Dash;
        }

        context.DrawGeometry(fill, edge, shape);
        if (Held > 0)
        {
            context.DrawGeometry(DialGeometry.Faded(text, 0.35), null, DialGeometry.Sector(Centre, inner, outer, from, from + (ShownLength * Math.Min(1, Held))));
        }

        if (IsKeyboardFocused)
        {
            context.DrawGeometry(null, new Pen(text, 3), DialGeometry.Sector(Centre, inner - 5, outer + 5, from - 2, to + 2));
        }

        if (near && !Item.IsDone)
        {
            // The ends that change the length.
            var grip = new Pen(text, 4) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
            foreach (var at in new[] { from + 4, to - 4 })
            {
                context.DrawLine(grip, DialGeometry.At(Centre, inner + 8, at), DialGeometry.At(Centre, outer - 8, at));
            }
        }

        if (Callout is { } place)
        {
            DrawCallout(context, place, colour, Item.IsDone ? muted : text, muted, outer, from + (ShownLength / 2));
        }
    }

    private void DrawCallout(DrawingContext context, Point place, Brush colour, Brush text, Brush muted, double outer, double middle)
    {
        const double Width = 180;
        var right = place.X > Centre.X;
        var leader = new Pen(DialGeometry.Faded(colour, 0.8), 1.5);
        var bend = DialGeometry.At(Centre, 398, middle);
        context.DrawLine(leader, DialGeometry.At(Centre, outer, middle), bend);
        context.DrawLine(leader, bend, new Point(place.X + (right ? -6 : 6), place.Y));
        var title = (Item.IsDone ? "✓ " : Item.IsTop ? "★ " : string.Empty) + Item.Title;
        var name = DialGeometry.Text(this, title, 18, text, "GM.BodyStrongFont", Width);
        var time = DialGeometry.Text(this, Hint ?? Item.TimeText, 15, muted, width: Width);
        var left = right ? place.X : place.X - Width;
        name.TextAlignment = time.TextAlignment = right ? TextAlignment.Left : TextAlignment.Right;

        // A clear patch behind the two lines, so the whole box takes a press and a hold.
        context.DrawRectangle(Brushes.Transparent, IsKeyboardFocused ? new Pen(text, 1.5) : null, new Rect(left - 2, place.Y - 20, Width + 4, 40));
        context.DrawText(name, new Point(left, place.Y - 20));
        context.DrawText(time, new Point(left, place.Y + 1));
    }

    private void Slide(DependencyProperty property, double to, bool jump)
    {
        if (jump)
        {
            BeginAnimation(property, null);
            SetValue(property, to);
            return;
        }

        if (Math.Abs((double)GetValue(property) - to) < 0.01)
        {
            return;
        }

        BeginAnimation(property, new DoubleAnimation(to, Spring) { EasingFunction = new BackEase { Amplitude = 0.35, EasingMode = EasingMode.EaseOut } });
    }
}
