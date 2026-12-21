using System.Runtime.ExceptionServices;
using System.Windows;
using GoalMaker.App.Controls;
using GoalMaker.App.ViewModels;
using GoalMaker.Core.Composer;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Tests;

/// <summary>
/// The ring's mouse gestures (docs/day-dial.md, "Gestures"), driven at points of its canvas: no window
/// opens and the real pointer stays where it is.
/// </summary>
public sealed class DialGestureTests
{
    private static readonly DateOnly Today = new(2026, 9, 18);

    [Fact]
    public void DraggingABlockMovesItAndUndoPutsItBack() => OnRing((planner, face, ring) =>
    {
        var id = Plan(planner, "Write", new TimeOnly(9, 0), 60);
        ring.Redraw();

        Drag(ring, Arc(ring, id), At(ring, (9 * 60) + 30), At(ring, (10 * 60) + 30), At(ring, (11 * 60) + 30));

        Assert.Equal(new TimeOnly(11, 0), planner.Task("Write").PlannedTime);
        face.Undo();
        Assert.Equal(new TimeOnly(9, 0), planner.Task("Write").PlannedTime);
    });

    [Fact]
    public void DraggingAnEndChangesTheLength() => OnRing((planner, _, ring) =>
    {
        var id = Plan(planner, "Write", new TimeOnly(9, 0), 60);
        ring.Redraw();

        Drag(ring, Arc(ring, id), At(ring, (10 * 60) - 2), At(ring, 11 * 60));

        Assert.Equal((new TimeOnly(9, 0), 120), (planner.Task("Write").PlannedTime!.Value, planner.Task("Write").DurationMinutes!.Value));
    });

    [Theory]
    [InlineData(150, true, 0)]
    [InlineData(470, false, 1)]
    public void DroppingOnTheMiddleUntimesAndPastTheEdgeSendsToTomorrow(int radius, bool today, int days) => OnRing((planner, _, ring) =>
    {
        var id = Plan(planner, "Write", new TimeOnly(9, 0), 60);
        ring.Redraw();

        Drag(ring, Arc(ring, id), At(ring, (9 * 60) + 30), At(ring, (9 * 60) + 30, radius));

        Assert.Equal(Today.AddDays(days), planner.Task("Write").PlannedDate);
        Assert.Equal(!today, planner.Task("Write").PlannedTime is not null);
    });

    [Fact]
    public void ATrayTaskDraggedOntoTheRingIsScheduledAndAPickedOneLandsWhereClicked() => OnRing((planner, face, ring) =>
    {
        var dragged = Plan(planner, "Call", null, 30);
        var picked = Plan(planner, "Post", null, 30);
        ring.Redraw();

        ring.BeginTrayDrag(face.Find(dragged)!, new Point(1500, 100));
        ring.DragTo(At(ring, (15 * 60) + 15));
        ring.LetGo(At(ring, (15 * 60) + 15));
        ring.BeginTrayDrag(face.Find(picked)!, new Point(1500, 100));
        ring.LetGo(new Point(1500, 100));
        Assert.Equal(picked, face.SelectedId);
        Assert.True(ring.Press(At(ring, 17 * 60), ring));

        Assert.Equal(new TimeOnly(15, 0), planner.Task("Call").PlannedTime);
        Assert.Equal(new TimeOnly(17, 0), planner.Task("Post").PlannedTime);
    });

    [Fact]
    public void ChoosingAFaceShowsItAndLettingGoOfOneDoesNot() => OnRing((_, face, _) =>
    {
        face.IsTomorrow = true;
        face.IsToday = false;
        Assert.True(face.IsTomorrow);
        face.IsToday = true;
        Assert.False(face.IsTomorrow);
    });

    [Fact]
    public void OnlyAFullHoldLetGoCompletes() => OnRing((planner, _, ring) =>
    {
        var id = Plan(planner, "Write", new TimeOnly(9, 0), 60);
        ring.Redraw();

        var at = At(ring, (9 * 60) + 30);
        ring.Press(at, Arc(ring, id));
        ring.LetGo(at);
        Assert.Equal(TaskState.Open, planner.Task("Write").State);

        ring.Press(at, Arc(ring, id));
        Thread.Sleep(DialRules.HoldMs + 50);
        ring.LetGo(at);
        Assert.Equal(TaskState.Done, planner.Task("Write").State);
    });

    private static Point At(DialRing ring, int minute, double radius = DialRules.RingRadius) =>
        DialGeometry.At(new Point(ring.Width / 2, ring.Height / 2), radius, minute);

    private static DialArc Arc(DialRing ring, string id) => ring.Children.OfType<DialArc>().Single(arc => arc.Item.Id == id);

    private static void Drag(DialRing ring, DialArc arc, Point from, params Point[] through)
    {
        ring.Press(from, arc);
        foreach (var point in through)
        {
            ring.DragTo(point);
        }

        ring.LetGo(through[^1]);
    }

    private static string Plan(TestPlanner planner, string title, TimeOnly? at, int? length) =>
        planner.Tasks.Add(new ComposerDraft(title, Today, at, [], null, null, false, false, null, null, [], length))!.Id;

    private static void OnRing(Action<TestPlanner, DialViewModel, DialRing> test)
    {
        Exception? failure = null;
        var thread = new Thread(() =>
        {
            try
            {
                using var planner = new TestPlanner();
                var habits = new HabitsViewModel(planner.Habits, planner.Goals, planner.Settings, planner.Strings, planner.Time, () => true, action => action());
                using var face = new DialViewModel(
                    planner.Tasks, planner.Areas, planner.Habits, habits, planner.Events, planner.Settings, planner.Strings, _ => null,
                    planner.Time, planner.Tick, action => action(), _ => { }, () => { });
                var ring = new DialRing { MotionReduced = true, ViewModel = face };
                test(planner, face, ring);
            }
            catch (Exception error)
            {
                failure = error;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        thread.Join();
        if (failure is not null)
        {
            ExceptionDispatchInfo.Capture(failure).Throw();
        }
    }
}
