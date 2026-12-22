using System.Globalization;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using GoalMaker.App.ViewModels;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Controls;

/// <summary>
/// The 24-hour ring (docs/day-dial.md): blocks, callouts, habit marks and the hand, with the mouse
/// gestures and the keys. It only tells the view model what the owner meant; the rules are DialRules.
/// </summary>
public sealed class DialRing : Canvas
{
    public const double WideWidth = 1280;
    public const double NarrowWidth = 920;
    public const double FullHeight = 920;

    /// <summary>How far the pointer goes before a press becomes a drag.</summary>
    private const double Slop = 7;

    /// <summary>A tray task dragged this far out has left the ring.</summary>
    private const double Beyond = 486;

    private const double CalloutGap = 42;
    private readonly DialBackdrop backdrop = new();
    private readonly Dictionary<string, DialArc> arcs = new(StringComparer.Ordinal);
    private readonly List<Button> marks = [];
    private readonly DialHand hand = new();
    private readonly DispatcherTimer holding;
    private DialDrag? drag;
    private DialViewModel? viewModel;

    public DialRing()
    {
        Height = FullHeight;
        Width = WideWidth;
        Background = Brushes.Transparent;
        Children.Add(backdrop);
        Children.Add(hand);
        holding = new DispatcherTimer(TimeSpan.FromMilliseconds(30), DispatcherPriority.Render, (_, _) => Hold(), Dispatcher) { IsEnabled = false };
        hand.GotKeyboardFocus += (_, _) => hand.InvalidateVisual();
        hand.LostKeyboardFocus += (_, _) => hand.InvalidateVisual();
    }

    /// <summary>Set by the page: whether a point of the ring's canvas is over the tray, where a drop takes the time away.</summary>
    public Func<Point, bool>? IsOverTray { get; set; }

    /// <summary>Motion is reduced: blocks jump, nothing springs.</summary>
    public bool MotionReduced { get; set; }

    public DialViewModel? ViewModel
    {
        get => viewModel;
        set
        {
            viewModel = value;
            backdrop.ViewModel = value;
        }
    }

    private Point Centre => new(Width / 2, Height / 2);

    public void Complete(string id) => ViewModel?.ToggleDone(id);

    /// <summary>Draws the face again, keeping the blocks it already has, so focus stays where it was.</summary>
    public void Redraw()
    {
        if (viewModel is not { } face)
        {
            return;
        }

        var focused = arcs.FirstOrDefault(pair => pair.Value.IsKeyboardFocused).Key;
        var centre = Centre;
        backdrop.Width = Width;
        backdrop.Height = Height;
        backdrop.Centre = centre;

        foreach (var gone in arcs.Keys.Where(id => face.Blocks.All(block => block.Id != id)).ToList())
        {
            Children.Remove(arcs[gone]);
            arcs.Remove(gone);
        }

        var order = 0;
        foreach (var item in face.Blocks)
        {
            var isNew = !arcs.TryGetValue(item.Id, out var arc);
            if (arc is null)
            {
                arc = Make(item);
                arcs[item.Id] = arc;
                Children.Insert(Children.IndexOf(hand), arc);
            }

            arc.Item = item;
            arc.Width = Width;
            arc.Height = Height;
            arc.Centre = centre;
            arc.Hint = null;
            arc.Held = 0;
            arc.IsLeaving = false;
            arc.IsHandled = false;
            KeyboardNavigation.SetTabIndex(arc, ++order);
            AutomationProperties.SetName(arc, item.AccessibleName);
            arc.MoveTo(item.Start!.Value, item.Length, isNew || MotionReduced);
        }

        PlaceCallouts();
        PlaceMarks(face);
        hand.Width = Width;
        hand.Height = Height;
        hand.Centre = centre;
        hand.Minute = face.ViewMinute;
        hand.Label = face.Clock(face.ViewMinute);
        hand.Visibility = face.IsToday ? Visibility.Visible : Visibility.Collapsed;
        AutomationProperties.SetName(hand, string.Format(CultureInfo.CurrentCulture, Resource("Dial.Hand"), hand.Label));
        KeyboardNavigation.SetTabIndex(hand, 0);
        hand.InvalidateVisual();
        Tell();

        if (focused is not null && arcs.TryGetValue(focused, out var again) && !again.IsKeyboardFocused)
        {
            again.Focus();
        }
    }

    /// <summary>A task dragged in from the tray; a press let go without moving picks it instead.</summary>
    public void BeginTrayDrag(DialTaskViewModel item, Point at)
    {
        if (viewModel is null)
        {
            return;
        }

        drag = new DialDrag(item, 0, fromTray: true, at) { Length = item.Length };
        CaptureMouse();
    }

    /// <summary>
    /// A press at a point of the canvas on <paramref name="source"/> (a block, the hand or the ring itself);
    /// true when the ring took it. The mouse overrides come here, and so can a test.
    /// </summary>
    public bool Press(Point at, object source, int clicks = 1)
    {
        if (viewModel is not { } face)
        {
            return false;
        }

        if (ReferenceEquals(source, hand))
        {
            hand.Focus();
            drag = new DialDrag(null, 0, fromTray: false, at) { IsHand = true };
            CaptureMouse();
            Scrub(at);
            return true;
        }

        if (source is DialArc arc)
        {
            arc.Focus();
            if (clicks == 2)
            {
                face.Open(arc.Item.Id);
                return true;
            }

            drag = new DialDrag(arc.Item, EdgeAt(arc, at), fromTray: false, at)
            {
                Start = arc.Item.Start!.Value,
                Length = arc.Item.Length,
                GrabRadius = (at - Centre).Length,
                LastAngle = AngleOf(at),
            };
            CaptureMouse();
            holding.Start();
            return true;
        }

        // The click path: a picked tray task lands where the ring is clicked.
        var radius = (at - Centre).Length;
        if (face.SelectedId is { } picked && face.Find(picked) is not null && radius > DialRules.InnerRadius - 20 && radius < DialRules.OuterRadius + 40)
        {
            face.Place(picked, DialRules.Snap(MinuteAt(at), face.Step));
            return true;
        }

        face.SelectedId = null;
        return false;
    }

    /// <summary>The pointer moved while something is pressed.</summary>
    public void DragTo(Point at)
    {
        if (drag is null || viewModel is not { } face)
        {
            return;
        }

        if (drag.IsHand)
        {
            Scrub(at);
            return;
        }

        if (!drag.Moved && (at - drag.Down).Length < Slop)
        {
            return;
        }

        drag.Moved = true;
        holding.Stop();
        drag.Track((at - Centre).Length, drag.Clock.Elapsed.TotalMilliseconds);
        drag.OverTray = IsOverTray?.Invoke(at) ?? false;
        if (drag.FromTray)
        {
            PreviewTray(face, at);
        }
        else
        {
            PreviewArc(face, at);
        }
    }

    /// <summary>The press is let go.</summary>
    public void LetGo(Point at)
    {
        if (drag is null || viewModel is not { } face)
        {
            return;
        }

        var done = drag;
        drag = null;
        holding.Stop();
        ReleaseMouseCapture();
        if (done.IsHand || done.Item is not { } item)
        {
            return;
        }

        if (done.FromTray)
        {
            DropTray(face, done, item, at);
        }
        else
        {
            var outcome = DialRules.Release(new DialRelease(
                done.Moved,
                !item.IsDone,
                done.Clock.Elapsed.TotalMilliseconds,
                done.Edge != 0,
                (at - Centre).Length,
                done.GrabRadius,
                done.Speed,
                done.OverTray ? DialDrop.Untime : DialDrop.None));
            switch (outcome)
            {
                case DialOutcome.Complete:
                    face.ToggleDone(item.Id);
                    break;
                case DialOutcome.Move:
                    face.Place(item.Id, done.Start);
                    break;
                case DialOutcome.Resize:
                    face.Resize(item.Id, done.Start, done.Length);
                    break;
                case DialOutcome.Tomorrow:
                    face.SendAway(item.Id);
                    break;
                case DialOutcome.Untime:
                    face.Untime(item.Id);
                    break;
            }
        }

        Redraw();
    }

    protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        e.Handled = !e.Handled && Press(e.GetPosition(this), e.Source, e.ClickCount);
    }

    protected override void OnMouseMove(MouseEventArgs e)
    {
        base.OnMouseMove(e);
        DragTo(e.GetPosition(this));
    }

    protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonUp(e);
        LetGo(e.GetPosition(this));
    }

    protected override void OnLostMouseCapture(MouseEventArgs e)
    {
        base.OnLostMouseCapture(e);
        if (drag is not null && !ReferenceEquals(Mouse.Captured, this))
        {
            var cancelled = drag;
            drag = null;
            holding.Stop();
            if (cancelled is { FromTray: true, Item: { } item } && arcs.Remove(item.Id, out var ghost))
            {
                Children.Remove(ghost);
            }

            Redraw();
        }
    }

    protected override void OnPreviewKeyDown(KeyEventArgs e)
    {
        base.OnPreviewKeyDown(e);
        if (viewModel is not { } face)
        {
            return;
        }

        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Escape && drag is not null)
        {
            ReleaseMouseCapture();
            e.Handled = true;
            return;
        }

        var direction = key is Key.Right or Key.Down ? 1 : key is Key.Left or Key.Up ? -1 : 0;
        if (hand.IsKeyboardFocused)
        {
            if (direction != 0)
            {
                face.Scrub(DialRules.Snap(face.ViewMinute + (direction * 5), 5));
                e.Handled = true;
            }
            else if (key == Key.Home)
            {
                face.BackToNow();
                e.Handled = true;
            }

            return;
        }

        if (arcs.Values.FirstOrDefault(one => one.IsKeyboardFocused) is not { } arc)
        {
            return;
        }

        var id = arc.Item.Id;
        var modifiers = Keyboard.Modifiers;
        if (direction != 0)
        {
            face.Nudge(id, modifiers.HasFlag(ModifierKeys.Shift) ? 1 : modifiers.HasFlag(ModifierKeys.Alt) ? -1 : 0, direction);
        }
        else if (modifiers != ModifierKeys.None)
        {
            return;
        }
        else
        {
            switch (key)
            {
                case Key.Enter:
                    face.Open(id);
                    break;
                case Key.Space:
                    face.ToggleDone(id);
                    break;
                case Key.T:
                    face.SendAway(id);
                    break;
                case Key.U:
                    face.Untime(id);
                    break;
                case Key.Delete:
                    face.Drop(id);
                    break;
                default:
                    return;
            }
        }

        e.Handled = true;
    }

    private static List<double> Spread(List<double> wishes, double gap, double low, double high)
    {
        var previous = low - gap;
        for (var i = 0; i < wishes.Count; i++)
        {
            previous = wishes[i] = Math.Max(wishes[i], Math.Max(previous + gap, low));
        }

        var next = high + gap;
        for (var i = wishes.Count - 1; i >= 0; i--)
        {
            next = wishes[i] = Math.Min(wishes[i], next - gap);
        }

        return wishes;
    }

    private static double Around(double minutes) => ((((minutes + 720) % DialRules.Day) + DialRules.Day) % DialRules.Day) - 720;

    private DialArc Make(DialTaskViewModel item)
    {
        var arc = new DialArc(item);
        arc.GotKeyboardFocus += (_, _) => Tell();
        arc.LostKeyboardFocus += (_, _) => Tell();
        arc.MouseEnter += (_, _) => Tell();
        arc.MouseLeave += (_, _) => Tell();
        arc.ContextMenu = new ContextMenu();
        arc.ContextMenuOpening += (_, _) => FillMenu(arc);
        return arc;
    }

    private void FillMenu(DialArc arc)
    {
        if (viewModel is not { } face)
        {
            return;
        }

        var item = arc.Item;
        var menu = arc.ContextMenu!;
        menu.Items.Clear();
        void Add(string key, Action action, bool isChecked = false)
        {
            var entry = new MenuItem { Header = Resource(key), IsChecked = isChecked };
            entry.Click += (_, _) => action();
            menu.Items.Add(entry);
        }

        Add(item.IsDone ? "Dial.MenuReopen" : "Dial.MenuDone", () => face.ToggleDone(item.Id));
        Add("Dial.MenuOpen", () => face.Open(item.Id));
        Add(face.IsTomorrow ? "Dial.MenuToToday" : "Dial.MenuToTomorrow", () => face.SendAway(item.Id));
        Add("Dial.MenuUntime", () => face.Untime(item.Id));
        Add("Dial.MenuTop", () => face.ToggleTop(item.Id), item.IsTop);
        Add("Dial.MenuDrop", () => face.Drop(item.Id));
    }

    private void Tell()
    {
        backdrop.Focused = (arcs.Values.FirstOrDefault(arc => arc.IsMouseOver) ?? arcs.Values.FirstOrDefault(arc => arc.IsKeyboardFocused))?.Item;
        backdrop.InvalidateVisual();
    }

    // Callouts stand left and right of the ring, level with their block where there is room.
    private void PlaceCallouts()
    {
        var wide = Width >= WideWidth;
        static double Middle(DialArc arc) => arc.Item.Start!.Value + (arc.Item.Length / 2.0);
        foreach (var side in arcs.Values.Where(arc => arc.Item.Start is not null).GroupBy(arc => DialRules.Angle(Middle(arc)) < 180))
        {
            var sorted = side
                .Select(arc => (Arc: arc, DialGeometry.At(Centre, 414, Middle(arc)).Y))
                .OrderBy(entry => entry.Y)
                .ToList();
            var ys = Spread([.. sorted.Select(entry => entry.Y)], CalloutGap, 30, Height - 30);
            for (var i = 0; i < sorted.Count; i++)
            {
                sorted[i].Arc.Callout = wide ? new Point(Centre.X + (side.Key ? 448 : -448), ys[i]) : null;
                sorted[i].Arc.InvalidateVisual();
            }
        }
    }

    private void PlaceMarks(DialViewModel face)
    {
        foreach (var mark in marks)
        {
            Children.Remove(mark);
        }

        marks.Clear();
        foreach (var row in face.Habits.Where(row => row.Habit.RemindAt is not null))
        {
            var minute = DialRules.DayMinute(row.Habit.RemindAt!.Value, face.StartHour);
            var place = DialGeometry.At(Centre, DialGeometry.HabitRadius, minute);
            var button = new Button
            {
                Width = 42,
                Height = 42,
                Style = TryFindResource("DialMark") as Style,
                Content = new DialMarkFace(row.RingText.Length == 0 ? row.Name[..1] : row.RingText, row.Fraction, row.IsDone),
                Command = face.IsToday ? row.CheckInCommand : null,
                IsEnabled = face.IsToday,
                ToolTip = $"{row.Name} · {face.Clock(minute)}",
            };
            AutomationProperties.SetName(button, $"{row.ButtonText}, {face.Clock(minute)}");
            ToolTipService.SetShowOnDisabled(button, true);
            SetLeft(button, place.X - 21);
            SetTop(button, place.Y - 21);
            marks.Add(button);
            Children.Add(button);
        }
    }

    private int EdgeAt(DialArc arc, Point at)
    {
        var radius = (at - Centre).Length;
        if (arc.Item.IsDone || radius < DialRules.InnerRadius - 4 || radius > DialRules.OuterRadius + 4)
        {
            return 0;
        }

        // Within 18 ring units of an end, but never more than a third of the block.
        var reach = Math.Min(18 / (radius * 2 * Math.PI) * DialRules.Day, arc.Item.Length / 3.0);
        var minute = MinuteAt(at);
        var start = arc.Item.Start!.Value;
        if (Math.Abs(Around(minute - start)) <= reach)
        {
            return -1;
        }

        return Math.Abs(Around(minute - start - arc.Item.Length)) <= reach ? 1 : 0;
    }

    private double AngleOf(Point at)
    {
        var from = at - Centre;
        return ((Math.Atan2(from.X, -from.Y) * 180 / Math.PI) + 360) % 360;
    }

    private double MinuteAt(Point at)
    {
        var minute = ((AngleOf(at) / 360 * DialRules.Day) + 720) % DialRules.Day;
        return viewModel is { } face && minute < DialRules.DayStart(face.StartHour) ? minute + DialRules.Day : minute;
    }

    private void Scrub(Point at) => viewModel?.Scrub(DialRules.Snap(MinuteAt(at), 5));

    private void PreviewArc(DialViewModel face, Point at)
    {
        var item = drag!.Item!;
        if (!arcs.TryGetValue(item.Id, out var arc))
        {
            return;
        }

        var radius = (at - Centre).Length;
        var angle = AngleOf(at);
        if (radius >= 120)
        {
            drag.Turned += ((((angle - drag.LastAngle) + 540) % 360) - 180) / 360 * DialRules.Day;
        }

        drag.LastAngle = angle;
        var step = face.Step;
        var dayStart = DialRules.DayStart(face.StartHour);
        var origin = item.Start!.Value;
        var end = origin + item.Length;
        if (drag.Edge > 0)
        {
            var to = Math.Clamp(DialRules.Snap(end + drag.Turned, step), origin + DialRules.MinLength, dayStart + DialRules.Day);
            (drag.Start, drag.Length) = (origin, to - origin);
        }
        else if (drag.Edge < 0)
        {
            var from = Math.Clamp(DialRules.Snap(origin + drag.Turned, step), dayStart, end - DialRules.MinLength);
            (drag.Start, drag.Length) = (from, end - from);
        }
        else
        {
            drag.Start = DialRules.Fit(DialRules.Snap(origin + drag.Turned, step), item.Length, face.StartHour);
        }

        var outcome = DialRules.Release(new DialRelease(
            true, Edge: drag.Edge != 0, Radius: radius, GrabRadius: drag.GrabRadius, Over: drag.OverTray ? DialDrop.Untime : DialDrop.None));
        var leaving = outcome is DialOutcome.Tomorrow or DialOutcome.Untime;
        arc.IsHandled = true;
        arc.IsLeaving = leaving;
        arc.Hint = outcome switch
        {
            DialOutcome.Tomorrow => Resource(face.IsTomorrow ? "Dial.DropToday" : "Dial.DropTomorrow"),
            DialOutcome.Untime => Resource("Dial.DropUntime"),
            _ => face.Range(drag.Start, drag.Length),
        };
        arc.MoveTo(drag.Start, drag.Length, jump: true);
        MakeRoom(face, item.Id, leaving ? null : drag.Start, drag.Length);
        backdrop.Focused = item with { Start = drag.Start, Length = drag.Length, Detail = arc.Hint };
        backdrop.InvalidateVisual();
    }

    private void PreviewTray(DialViewModel face, Point at)
    {
        var item = drag!.Item!;
        var radius = (at - Centre).Length;
        var onRing = !drag.OverTray && radius > DialGeometry.CentreRadius - 40 && radius < Beyond;
        if (!arcs.TryGetValue(item.Id, out var ghost))
        {
            ghost = new DialArc(item with { Lane = 0, Lanes = 1 }) { Width = Width, Height = Height, Centre = Centre, IsHandled = true, IsHitTestVisible = false };
            arcs[item.Id] = ghost;
            Children.Insert(Children.IndexOf(hand), ghost);
        }

        ghost.Visibility = onRing ? Visibility.Visible : Visibility.Collapsed;
        drag.Start = DialRules.Fit(DialRules.Snap(MinuteAt(at) - (item.Length / 2.0), face.Step), item.Length, face.StartHour);
        drag.OnRing = onRing;
        ghost.MoveTo(drag.Start, item.Length, jump: true);
        MakeRoom(face, item.Id, onRing ? drag.Start : null, item.Length);
        backdrop.Focused = onRing ? item with { Start = drag.Start } : null;
        backdrop.InvalidateVisual();
    }

    private void DropTray(DialViewModel face, DialDrag done, DialTaskViewModel item, Point at)
    {
        if (arcs.Remove(item.Id, out var ghost))
        {
            Children.Remove(ghost);
        }

        if (!done.Moved)
        {
            face.SelectedId = face.SelectedId == item.Id ? null : item.Id;
        }
        else if (done.OnRing)
        {
            face.Place(item.Id, done.Start);
        }
        else if (!done.OverTray && (at - Centre).Length >= Beyond)
        {
            face.SendAway(item.Id);
        }
    }

    private void MakeRoom(DialViewModel face, string id, int? start, int length)
    {
        var room = start is { } from ? face.RoomFor(id, from, length) : new Dictionary<string, int>();
        foreach (var (other, arc) in arcs.Where(pair => pair.Key != id))
        {
            var moved = room.TryGetValue(other, out var at) ? at : arc.Item.Start!.Value;
            arc.MoveTo(moved, arc.Item.Length, MotionReduced);
        }
    }

    // A still press fills the block; let go once it is full to finish the task.
    private void Hold()
    {
        if (drag is not { Moved: false, Item: { IsDone: false } item } || !arcs.TryGetValue(item.Id, out var arc))
        {
            holding.Stop();
            return;
        }

        arc.Held = drag.Clock.Elapsed.TotalMilliseconds / DialRules.HoldMs;
        arc.Hint = arc.Held >= 1 ? Resource("Dial.LetGo") : null;
        arc.InvalidateVisual();
    }

    private string Resource(string key) => TryFindResource(key) as string ?? key;
}
