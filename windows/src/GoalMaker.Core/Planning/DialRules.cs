using System.Globalization;

namespace GoalMaker.Core.Planning;

/// <summary>
/// The Day Dial's rules (docs/day-dial.md), shared with Android through contracts/vectors/dial.json.
/// Times are day minutes: minutes from the planning date's midnight, within the day that starts at the
/// day's start hour, so 01:30 with a 04:00 start is 1530.
/// </summary>
public static class DialRules
{
    public const int Day = 1440;

    /// <summary>What a task with no length is drawn and counted as. Never saved.</summary>
    public const int DefaultLength = 30;

    public const int MinLength = 5;
    public const int HoldMs = 800;

    /// <summary>The middle of the ring's band, the ring unit every radius is told in.</summary>
    public const double RingRadius = 342;

    public const double InnerRadius = 300;
    public const double OuterRadius = 384;
    private const double CentreRadius = 190;
    private const double FlickRadius = 446;
    private const double FlickSpeed = 1.1;
    private const double GrabAllowance = 50;

    private static readonly (int Minute, int Red, int Green, int Blue, double Alpha)[] Keys =
    [
        (0, 40, 60, 160, 0.22),
        (300, 60, 70, 170, 0.20),
        (390, 255, 130, 80, 0.24),
        (540, 255, 200, 110, 0.14),
        (780, 150, 205, 255, 0.08),
        (1020, 255, 190, 90, 0.14),
        (1155, 255, 100, 70, 0.26),
        (1260, 90, 70, 180, 0.22),
        (1440, 40, 60, 160, 0.22),
    ];

    public static int DayStart(int startHour) => startHour * 60;

    public static int DayMinute(TimeOnly clock, int startHour)
    {
        var minute = (clock.Hour * 60) + clock.Minute;
        return minute < DayStart(startHour) ? minute + Day : minute;
    }

    public static TimeOnly Clock(int dayMinute)
    {
        var minute = ((dayMinute % Day) + Day) % Day;
        return new TimeOnly(minute / 60, minute % 60);
    }

    /// <summary>Degrees on the ring: noon at the top is 0, clockwise.</summary>
    public static double Angle(double dayMinute) => ((((dayMinute - 720) / Day * 360) % 360) + 360) % 360;

    public static int Snap(double minute, int step) => (int)Math.Floor((minute / step) + 0.5) * step;

    /// <summary>A start held between the day's start and its end less the length.</summary>
    public static int Fit(int start, int length, int startHour) =>
        Math.Max(DayStart(startHour), Math.Min(start, DayStart(startHour) + Day - length));

    public static (int Wake, int Bed) Sleep(TimeOnly wake, TimeOnly bed, int startHour)
    {
        var up = Math.Max((wake.Hour * 60) + wake.Minute, DayStart(startHour));
        var down = DayMinute(bed, startHour);
        return (up, down <= up ? down + Day : down);
    }

    public static IReadOnlyDictionary<string, DialLane> Lanes(IEnumerable<DialBlock> blocks)
    {
        var lanes = new Dictionary<string, DialLane>(StringComparer.Ordinal);
        var cluster = new List<(string Id, int Lane)>();
        var ends = new List<int>();
        var clusterEnd = int.MinValue;

        void Close()
        {
            foreach (var (id, lane) in cluster)
            {
                lanes[id] = new DialLane(lane, ends.Count);
            }

            cluster.Clear();
            ends.Clear();
        }

        foreach (var block in blocks.OrderBy(b => b.Start).ThenByDescending(b => b.End).ThenBy(b => b.Id, StringComparer.Ordinal))
        {
            if (block.Start >= clusterEnd)
            {
                Close();
            }

            var lane = ends.FindIndex(end => end <= block.Start);
            if (lane < 0)
            {
                lane = ends.Count;
                ends.Add(block.End);
            }
            else
            {
                ends[lane] = block.End;
            }

            cluster.Add((block.Id, lane));
            clusterEnd = Math.Max(clusterEnd, block.End);
        }

        Close();
        return lanes;
    }

    /// <summary>The stretches two or more blocks cover, merged.</summary>
    public static IReadOnlyList<(int Start, int End)> Booked(IEnumerable<DialBlock> blocks)
    {
        var points = blocks.SelectMany(b => new[] { (At: b.Start, Delta: 1), (At: b.End, Delta: -1) })
            .OrderBy(p => p.At).ThenBy(p => p.Delta);
        var stretches = new List<(int Start, int End)>();
        var depth = 0;
        var from = 0;
        foreach (var (at, delta) in points)
        {
            depth += delta;
            if (depth == 2 && delta == 1)
            {
                from = at;
            }
            else if (depth == 1 && delta == -1 && at > from)
            {
                if (stretches.Count > 0 && from <= stretches[^1].End)
                {
                    stretches[^1] = (stretches[^1].Start, at);
                }
                else
                {
                    stretches.Add((from, at));
                }
            }
        }

        return stretches;
    }

    /// <summary>The new starts of the blocks that step aside for <paramref name="movedId"/>.</summary>
    public static IReadOnlyDictionary<string, int> MakeRoom(IReadOnlyList<DialBlock> blocks, string movedId, int min, int max)
    {
        var starts = new Dictionary<string, int>(StringComparer.Ordinal);
        if (blocks.FirstOrDefault(b => b.Id == movedId) is not { } moved)
        {
            return starts;
        }

        static double Mid(DialBlock b) => (b.Start + b.End) / 2.0;
        static bool Hits(int start, int end, DialBlock b) => start < b.End && end > b.Start;

        var others = blocks.Where(b => b.Id != movedId).ToList();
        var fixedBlocks = others.Where(b => b.Fixed).ToList();
        foreach (var direction in new[] { 1, -1 })
        {
            var side = others
                .Where(b => !b.Fixed && (Mid(b) >= Mid(moved) ? 1 : -1) == direction)
                .OrderBy(b => direction * Mid(b)).ThenBy(b => b.Id, StringComparer.Ordinal);
            var placed = new List<DialBlock> { moved };
            foreach (var block in side)
            {
                var start = block.Start;
                if (placed.Any(p => Hits(start, start + block.Length, p)))
                {
                    while (placed.Concat(fixedBlocks).FirstOrDefault(p => Hits(start, start + block.Length, p)) is { } inWay)
                    {
                        start = direction == 1 ? inWay.End : inWay.Start - block.Length;
                    }
                }

                if (start < min || start + block.Length > max)
                {
                    start = block.Start;
                }

                if (start != block.Start)
                {
                    starts[block.Id] = start;
                }

                placed.Add(block with { Start = start, End = start + block.Length });
            }
        }

        return starts;
    }

    /// <summary>The first free start on the step at or after <paramref name="from"/> that ends by <paramref name="max"/>, or null.</summary>
    public static int? FreeSlot(IEnumerable<DialBlock> blocks, int from, int length, int max, int step)
    {
        int Up(int minute) => (int)Math.Ceiling(minute / (double)step) * step;

        var start = Up(from);
        foreach (var block in blocks.OrderBy(b => b.Start).ThenBy(b => b.Id, StringComparer.Ordinal))
        {
            if (start + length <= block.Start)
            {
                break;
            }

            if (block.End > start)
            {
                start = Up(block.End);
            }
        }

        return start + length <= max ? start : null;
    }

    public static DialCapacity Capacity(IReadOnlyList<DialLoad> tasks, int from, int wake, int bed)
    {
        var now = Math.Max(from, wake);
        var load = 0;
        var waiting = 0;
        var open = new List<DialBlock>();
        foreach (var task in tasks.Where(t => !t.Done))
        {
            var length = task.Length ?? DefaultLength;
            if (task.Start is not { } start)
            {
                load += length;
                continue;
            }

            var end = start + length;
            open.Add(new DialBlock(open.Count.ToString(CultureInfo.InvariantCulture), start, end));
            if (end <= now)
            {
                waiting++;
            }
            else
            {
                load += end - Math.Max(start, now);
            }
        }

        return new DialCapacity(load, Math.Max(0, bed - now), waiting, Booked(open).Sum(s => s.End - s.Start));
    }

    public static DialOutcome Release(DialRelease release)
    {
        if (!release.Moved)
        {
            return release.Completable && release.HeldMs >= HoldMs ? DialOutcome.Complete : DialOutcome.None;
        }

        if (release.Edge)
        {
            return DialOutcome.Resize;
        }

        if (release.Speed > FlickSpeed && release.Radius > OuterRadius)
        {
            return DialOutcome.Tomorrow;
        }

        return release.Over switch
        {
            DialDrop.Tomorrow => DialOutcome.Tomorrow,
            DialDrop.Untime => DialOutcome.Untime,
            _ when release.Radius < CentreRadius => DialOutcome.Untime,
            _ when release.Radius > Math.Max(FlickRadius, release.GrabRadius + GrabAllowance) => DialOutcome.Tomorrow,
            _ => DialOutcome.Move,
        };
    }

    public static DialSky Sky(int minute)
    {
        var at = ((minute % Day) + Day) % Day;
        var next = 1;
        while (Keys[next].Minute < at)
        {
            next++;
        }

        var a = Keys[next - 1];
        var b = Keys[next];
        var share = (at - a.Minute) / (double)(b.Minute - a.Minute);
        int Mix(int x, int y) => (int)Math.Floor(x + ((y - x) * share) + 0.5);
        return new DialSky(Mix(a.Red, b.Red), Mix(a.Green, b.Green), Mix(a.Blue, b.Blue), a.Alpha + ((b.Alpha - a.Alpha) * share), at is >= 360 and < 1170);
    }

    /// <summary>
    /// The strongest wash of the tint up to <paramref name="wish"/> that keeps every text on every surface
    /// at 4.5:1. Colours are "#RRGGBB".
    /// </summary>
    public static double SafeAlpha(DialSky tint, double wish, IReadOnlyList<string> surfaces, IReadOnlyList<string> texts)
    {
        var inks = texts.Select(t => Luminance(Parse(t))).ToList();
        var grounds = surfaces.Select(Parse).ToList();
        for (var step = 0; ; step++)
        {
            var alpha = wish - (step * 0.01);
            if (alpha <= 0)
            {
                return 0;
            }

            var reads = grounds.All(ground =>
            {
                var under = Luminance((
                    ground.Red + ((tint.Red - ground.Red) * alpha),
                    ground.Green + ((tint.Green - ground.Green) * alpha),
                    ground.Blue + ((tint.Blue - ground.Blue) * alpha)));
                return inks.All(ink => (Math.Max(ink, under) + 0.05) / (Math.Min(ink, under) + 0.05) >= 4.5);
            });
            if (reads)
            {
                return alpha;
            }
        }
    }

    private static (double Red, double Green, double Blue) Parse(string hex)
    {
        var value = int.Parse(hex.AsSpan(hex.Length - 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return ((value >> 16) & 255, (value >> 8) & 255, value & 255);
    }

    private static double Luminance((double Red, double Green, double Blue) colour)
    {
        static double Linear(double channel)
        {
            var c = channel / 255;
            return c <= 0.04045 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        return (0.2126 * Linear(colour.Red)) + (0.7152 * Linear(colour.Green)) + (0.0722 * Linear(colour.Blue));
    }
}
