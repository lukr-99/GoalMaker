using GoalMaker.Core.Composer;
using GoalMaker.Core.Planning;
using GoalMaker.Core.Tests.Sync;
using Microsoft.Extensions.Time.Testing;

namespace GoalMaker.Core.Tests.Planning;

/// <summary>The dial's changes and their exact undos on a real replica (docs/day-dial.md).</summary>
public sealed class DialActionsTests : IDisposable
{
    private static readonly DateOnly Today = new(2026, 10, 12);
    private static readonly DateOnly Tomorrow = Today.AddDays(1);
    private readonly TestReplica test = new();
    private readonly TaskList tasks;
    private readonly DialActions actions;
    private bool room = true;

    public DialActionsTests()
    {
        var time = new FakeTimeProvider(new DateTimeOffset(2026, 10, 12, 12, 0, 0, TimeSpan.Zero));
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        var rows = new NewRows(test.Catalog, () => TestReplica.Owner, time);
        var areas = new AreaList(test.Replica, rows, ["violet"], () => { });
        var tags = new TagList(test.Replica, rows, () => { });
        var projects = new ProjectList(test.Replica, rows, () => { });
        tasks = new TaskList(test.Replica, rows, areas, tags, projects, () => { }, () => Today);
        actions = new DialActions(tasks, () => Today, () => 4, () => 7 * 60, () => room);
    }

    public void Dispose() => test.Dispose();

    [Fact]
    public void AMoveMakesRoomAndOneUndoPutsEveryBlockBack()
    {
        var moved = Add("Write", Today, "09:00", 60);
        var neighbour = Add("Call", Today, "10:00", null);
        var before = (tasks.Find(moved)!, tasks.Find(neighbour)!);

        var done = actions.Place(moved, Today, 9 * 60 + 45)!;

        Assert.Equal(1, done.MadeRoom);
        Assert.Equal(new TimeOnly(9, 45), tasks.Find(moved)!.PlannedTime);
        Assert.Equal(new TimeOnly(10, 45), tasks.Find(neighbour)!.PlannedTime);
        Assert.Null(tasks.Find(neighbour)!.DurationMinutes);
        done.Undo();
        Assert.Equal(before, (tasks.Find(moved)!, tasks.Find(neighbour)!));
    }

    [Fact]
    public void MakingRoomNeverStepsABlockToBeforeTheWakeTime()
    {
        var early = Add("Run", Today, "06:00", 30);
        var first = Add("Call", Today, "07:00", 30);
        var moved = Add("Write", Today, "09:00", 60);

        // Earlier than the drop, the call would step to 6:45 and the run is already before the 7:00 wake.
        var done = actions.Place(moved, Today, (7 * 60) + 15)!;

        Assert.Equal(0, done.MadeRoom);
        Assert.Equal(new TimeOnly(7, 0), tasks.Find(first)!.PlannedTime);
        Assert.Equal(new TimeOnly(6, 0), tasks.Find(early)!.PlannedTime);
    }

    [Fact]
    public void WithMakingRoomOffNothingElseMoves()
    {
        room = false;
        var moved = Add("Write", Today, "09:00", 60);
        var neighbour = Add("Call", Today, "10:00", 30);

        Assert.Equal(0, actions.Place(moved, Today, 10 * 60)!.MadeRoom);
        Assert.Equal(new TimeOnly(10, 0), tasks.Find(neighbour)!.PlannedTime);
    }

    [Fact]
    public void SchedulingAnOverdueTaskCountsAMoveAndUndoTakesItBack()
    {
        var id = Add("Late", Today.AddDays(-2), null, null);
        var before = tasks.Find(id)!;

        var done = actions.Place(id, Today, 25 * 60)!;

        var after = tasks.Find(id)!;
        Assert.Equal((Today, new TimeOnly(1, 0), 1), (after.PlannedDate!.Value, after.PlannedTime!.Value, after.MovedCount));
        Assert.Null(after.DurationMinutes);
        done.Undo();
        Assert.Equal(before, tasks.Find(id));
    }

    [Fact]
    public void ResizeSendAwayUntimeDropAndTopAllUndoExactly()
    {
        var id = Add("Write", Today, "09:00", null);
        var before = tasks.Find(id)!;
        foreach (var change in new Func<DialUndo?>[]
        {
            () => actions.Resize(id, Today, 9 * 60, 90),
            () => actions.SendTo(id, Tomorrow),
            () => actions.Untime(id, Today),
            () => actions.Drop(id),
            () => actions.ToggleTop(id),
            () => actions.ToggleDone(id),
        })
        {
            var done = change()!;
            Assert.NotEqual(before, tasks.Find(id));
            done.Undo();
            Assert.Equal(before, tasks.Find(id));
        }
    }

    [Fact]
    public void UndoingARepeatingTasksTickTakesItsNextOccurrenceBack()
    {
        var id = tasks.Add(Draft("Stretch", Today, new TimeOnly(8, 0), 15) with { Repeat = "FREQ=DAILY" })!.Id;

        var done = actions.ToggleDone(id)!;

        Assert.Equal(15, tasks.Find(Occurrences.SuccessorId(id))!.DurationMinutes);
        done.Undo();
        Assert.Equal(TaskState.Open, tasks.Find(id)!.State);
        Assert.DoesNotContain(tasks.All(), task => task.Id == Occurrences.SuccessorId(id) && !task.Deleted);
    }

    [Fact]
    public void NothingToChangeGivesNoUndo()
    {
        var id = Add("Write", Today, "09:00", 30);
        Assert.Null(actions.Place(id, Today, 9 * 60));
        Assert.Null(actions.SendTo(id, Today));
        for (var i = 0; i < 3; i++)
        {
            actions.ToggleTop(Add($"Top {i}", Today, null, null));
        }

        Assert.Null(actions.ToggleTop(id));
    }

    [Fact]
    public void AFaceHasTimedTasksOnTheRingAndTheRestInTheTray()
    {
        var night = Add("Night", Today, "01:00", 30);
        var morning = Add("Morning", Today, "08:00", null);
        var loose = Add("Loose", Today, null, 20);
        var late = Add("Late", Today.AddDays(-1), "08:00", null);
        Add("Later", Tomorrow, null, null);

        var face = DialFace.Of(tasks.All(), Today, Today, 4);

        Assert.Equal([morning, night], face.Blocks.Select(entry => entry.Id));
        Assert.Equal(1500, face.Blocks[1].Start);
        Assert.Equal([loose, late], face.Tray.Select(entry => entry.Id));
        Assert.True(face.Tray[1].Overdue);
        Assert.Equal(3, face.Load().Count);
    }

    private static ComposerDraft Draft(string title, DateOnly day, TimeOnly? time, int? length) =>
        new(title, day, time, [], null, null, false, false, null, null, [], length);

    private string Add(string title, DateOnly day, string? time, int? length) =>
        tasks.Add(Draft(title, day, time is null ? null : TimeOnly.ParseExact(time, "HH:mm", null), length))!.Id;
}
