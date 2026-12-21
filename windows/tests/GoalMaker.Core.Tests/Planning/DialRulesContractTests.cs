using System.Globalization;
using System.Text.Json;
using GoalMaker.Core.Planning;

namespace GoalMaker.Core.Tests.Planning;

/// <summary>Every group of contracts/vectors/dial.json (docs/day-dial.md).</summary>
public sealed class DialRulesContractTests
{
    private static readonly JsonElement Vectors = ContractFiles.Load("vectors/dial.json").RootElement;

    [Fact]
    public void TimeOnTheRing()
    {
        foreach (var c in Cases("dayMinute"))
        {
            Assert.Equal(Int(c, "expect"), DialRules.DayMinute(Time(c, "clock"), Int(c, "startHour")));
        }

        foreach (var c in Cases("angle"))
        {
            Assert.Equal(c.GetProperty("expect").GetDouble(), DialRules.Angle(Int(c, "minute")), 6);
        }

        foreach (var c in Cases("snap"))
        {
            Assert.Equal(Int(c, "expect"), DialRules.Snap(Int(c, "minute"), Int(c, "step")));
        }

        foreach (var c in Cases("fit"))
        {
            Assert.Equal(Int(c, "expect"), DialRules.Fit(Int(c, "start"), Int(c, "length"), Int(c, "startHour")));
        }

        foreach (var c in Cases("sleep"))
        {
            var expect = c.GetProperty("expect");
            Assert.Equal((Int(expect, "wake"), Int(expect, "bed")), DialRules.Sleep(Time(c, "wake"), Time(c, "bed"), Int(c, "startHour")));
        }
    }

    [Fact]
    public void LanesBookedTimeAndRoom()
    {
        foreach (var c in Cases("lanes"))
        {
            var lanes = DialRules.Lanes(Blocks(c));
            var expect = c.GetProperty("expect").EnumerateObject().ToList();
            Assert.Equal(expect.Count, lanes.Count);
            foreach (var one in expect)
            {
                Assert.Equal(new DialLane(one.Value[0].GetInt32(), one.Value[1].GetInt32()), lanes[one.Name]);
            }
        }

        foreach (var c in Cases("booked"))
        {
            Assert.Equal(
                c.GetProperty("expect").EnumerateArray().Select(s => (s[0].GetInt32(), s[1].GetInt32())),
                DialRules.Booked(Blocks(c)));
        }

        foreach (var c in Cases("makeRoom"))
        {
            var starts = DialRules.MakeRoom(Blocks(c), c.GetProperty("moved").GetString()!, Int(c, "min"), Int(c, "max"));
            Assert.Equal(
                c.GetProperty("expect").EnumerateObject().Select(p => (p.Name, p.Value.GetInt32())).Order(),
                starts.Select(p => (p.Key, p.Value)).Order());
        }

        foreach (var c in Cases("freeSlot"))
        {
            Assert.Equal(Maybe(c, "expect"), DialRules.FreeSlot(Blocks(c), Int(c, "from"), Int(c, "length"), Int(c, "max"), Int(c, "step")));
        }
    }

    [Fact]
    public void OverAndFree()
    {
        foreach (var c in Cases("capacity"))
        {
            var tasks = c.GetProperty("tasks").EnumerateArray()
                .Select(t => new DialLoad(Maybe(t, "start"), Maybe(t, "length"), t.TryGetProperty("done", out var d) && d.GetBoolean()))
                .ToList();
            var capacity = DialRules.Capacity(tasks, Int(c, "from"), Int(c, "wake"), Int(c, "bed"));
            var expect = c.GetProperty("expect");
            Assert.Equal(
                (Int(expect, "load"), Int(expect, "room"), Int(expect, "over"), Int(expect, "waiting"), Int(expect, "bookedTwice")),
                (capacity.Load, capacity.Room, capacity.Over, capacity.Waiting, capacity.BookedTwice));
        }
    }

    [Fact]
    public void Releases()
    {
        foreach (var c in Cases("release"))
        {
            var release = new DialRelease(
                c.GetProperty("moved").GetBoolean(),
                c.TryGetProperty("completable", out var completable) && completable.GetBoolean(),
                Number(c, "heldMs", 0),
                c.TryGetProperty("edge", out _),
                Number(c, "radius", DialRules.RingRadius),
                Number(c, "grabRadius", DialRules.RingRadius),
                Number(c, "speed", 0),
                c.TryGetProperty("over", out var over) ? Enum.Parse<DialDrop>(over.GetString()!, ignoreCase: true) : DialDrop.None);
            var outcome = DialRules.Release(release).ToString().ToLowerInvariant();
            Assert.True(c.GetProperty("expect").GetString() == outcome, $"{c.GetProperty("name").GetString()}: {outcome}");
        }
    }

    [Fact]
    public void TheLight()
    {
        foreach (var c in Cases("light"))
        {
            var sky = DialRules.Sky(Int(c, "minute"));
            var expect = c.GetProperty("expect");
            var tint = expect.GetProperty("tint");
            Assert.Equal((tint[0].GetInt32(), tint[1].GetInt32(), tint[2].GetInt32()), (sky.Red, sky.Green, sky.Blue));
            Assert.InRange(sky.Alpha - expect.GetProperty("alpha").GetDouble(), -0.0005, 0.0005);
            Assert.Equal(expect.GetProperty("daylight").GetBoolean(), sky.Daylight);
        }

        foreach (var c in Cases("safeAlpha"))
        {
            var tint = c.GetProperty("tint");
            var sky = new DialSky(tint[0].GetInt32(), tint[1].GetInt32(), tint[2].GetInt32(), 0, false);
            var alpha = DialRules.SafeAlpha(sky, c.GetProperty("wish").GetDouble(), Strings(c, "surfaces"), Strings(c, "texts"));
            Assert.InRange(alpha - c.GetProperty("expect").GetDouble(), -0.0005, 0.0005);
        }
    }

    private static IEnumerable<JsonElement> Cases(string group) => Vectors.GetProperty(group).EnumerateArray();

    private static int Int(JsonElement c, string name) => c.GetProperty(name).GetInt32();

    private static int? Maybe(JsonElement c, string name) =>
        c.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetInt32() : null;

    private static double Number(JsonElement c, string name, double otherwise) =>
        c.TryGetProperty(name, out var value) ? value.GetDouble() : otherwise;

    private static TimeOnly Time(JsonElement c, string name) =>
        TimeOnly.ParseExact(c.GetProperty(name).GetString()!, "HH:mm", CultureInfo.InvariantCulture);

    private static List<string> Strings(JsonElement c, string name) =>
        [.. c.GetProperty(name).EnumerateArray().Select(v => v.GetString()!)];

    private static List<DialBlock> Blocks(JsonElement c) =>
    [
        .. c.GetProperty("blocks").EnumerateArray().Select(b => new DialBlock(
            b.GetProperty("id").GetString()!, Int(b, "start"), Int(b, "end"), b.TryGetProperty("fixed", out var f) && f.GetBoolean())),
    ];
}
