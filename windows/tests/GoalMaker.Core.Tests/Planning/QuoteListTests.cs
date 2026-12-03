using GoalMaker.Core.Planning;
using GoalMaker.Core.Sync;
using GoalMaker.Core.Tests.Sync;
using Microsoft.Extensions.Time.Testing;

namespace GoalMaker.Core.Tests.Planning;

/// <summary>Quotes on a real replica (docs/quotes.md, M11-03).</summary>
public sealed class QuoteListTests : IDisposable
{
    private readonly TestReplica test = new();
    private readonly FakeTimeProvider time = new(new DateTimeOffset(2026, 12, 3, 12, 0, 0, TimeSpan.Zero));
    private readonly QuoteList quotes;
    private int syncs;

    public QuoteListTests()
    {
        time.SetLocalTimeZone(TimeZoneInfo.Utc);
        var rows = new NewRows(test.Catalog, () => TestReplica.Owner, time);
        quotes = new QuoteList(test.Replica, rows, () => syncs++);
    }

    public void Dispose() => test.Dispose();

    [Fact]
    public void ANewQuoteIsCleanedMadeByTheOwnerAndGoesLast()
    {
        var changes = 0;
        quotes.Changed += (_, _) => changes++;

        var free = quotes.Add(new QuoteDraft("  Free time is not wasted time \n", " A friend "))!;
        var keep = quotes.Add(new QuoteDraft("Keep going\nevery day", "   "))!;

        Assert.Equal("Free time is not wasted time", free.Text);
        Assert.Equal("A friend", free.Author);
        Assert.Equal("Keep going\nevery day", keep.Text);
        Assert.Null(keep.Author);
        Assert.Equal(ProjectRules.Owner, free.MadeBy);
        Assert.True(keep.Position > free.Position);
        Assert.Null(quotes.Add(new QuoteDraft(" \n ", "Someone")));
        Assert.Equal([free.Id, keep.Id], quotes.All().Select(quote => quote.Id));
        Assert.True(test.Replica.IsPending("quotes", free.Id));
        Assert.True(test.Replica.IsPending("quotes", keep.Id));
        Assert.Equal(2, changes);
        Assert.Equal(2, syncs);
    }

    [Fact]
    public void LongWordsAndAnAuthorAreCutToTheirLimits()
    {
        var quote = quotes.Add(new QuoteDraft(new string('a', 450), new string('b', 250)))!;

        Assert.Equal(QuoteRules.MaxText, quote.Text.Length);
        Assert.Equal(QuoteRules.MaxAuthor, quote.Author!.Length);
    }

    [Fact]
    public void AnEditChangesTheWordsAndTheAuthorButNotBlankWords()
    {
        var quote = quotes.Add(new QuoteDraft("Free time is wasted"))!;

        Assert.True(quotes.Update(quote.Id, new QuoteDraft("Free time is not wasted time", "A friend")));
        Assert.False(quotes.Update(quote.Id, new QuoteDraft("   ", "Nobody")));
        Assert.False(quotes.Update("missing", new QuoteDraft("Words")));

        var edited = quotes.Get(quote.Id)!;
        Assert.Equal("Free time is not wasted time", edited.Text);
        Assert.Equal("A friend", edited.Author);

        Assert.True(quotes.Update(quote.Id, new QuoteDraft("Free time is not wasted time", " ")));
        Assert.Null(quotes.Get(quote.Id)!.Author);
    }

    [Fact]
    public void MovingSwapsNeighboursAndStopsAtTheEnds()
    {
        var a = quotes.Add(new QuoteDraft("A"))!;
        var b = quotes.Add(new QuoteDraft("B"))!;
        var c = quotes.Add(new QuoteDraft("C"))!;

        Assert.True(quotes.Move(c.Id, -1));
        Assert.Equal(["A", "C", "B"], quotes.All().Select(quote => quote.Text));
        Assert.True(quotes.Move(a.Id, 1));
        Assert.Equal(["C", "A", "B"], quotes.All().Select(quote => quote.Text));

        Assert.False(quotes.Move(c.Id, -1));
        Assert.False(quotes.Move(b.Id, 1));
        Assert.False(quotes.Move("missing", 1));
        Assert.Equal(["C", "A", "B"], quotes.All().Select(quote => quote.Text));
    }

    [Fact]
    public void QuotesWithTheSamePositionComeInTheOrderTheyWereMadeAndMovingSortsThemOut()
    {
        var first = quotes.Add(new QuoteDraft("First"))!;
        time.Advance(TimeSpan.FromMinutes(1));
        var second = quotes.Add(new QuoteDraft("Second"))!;
        // The phone added the second one at the same position, and that is how it arrives from the server.
        var row = test.Replica.Get("quotes", second.Id)!;
        row["position"] = first.Position;
        test.Replica.Put("quotes", row);
        Assert.Equal(["First", "Second"], quotes.All().Select(quote => quote.Text));

        Assert.True(quotes.Move(second.Id, -1));

        Assert.Equal(["Second", "First"], quotes.All().Select(quote => quote.Text));
    }

    [Fact]
    public void ADeleteLeavesATombstoneAndRestoreBringsItBackInItsPlace()
    {
        var a = quotes.Add(new QuoteDraft("A"))!;
        var b = quotes.Add(new QuoteDraft("B"))!;
        quotes.Add(new QuoteDraft("C"));

        Assert.True(quotes.Delete(b.Id));

        Assert.Null(quotes.Get(b.Id));
        Assert.Equal(["A", "C"], quotes.All().Select(quote => quote.Text));
        Assert.NotNull((string?)test.Replica.Get("quotes", b.Id)![SyncedTable.DeletedAt]);
        Assert.False(quotes.Delete(b.Id));
        Assert.False(quotes.Update(b.Id, new QuoteDraft("Gone")));
        Assert.False(quotes.Restore(a.Id));

        Assert.True(quotes.Restore(b.Id));

        Assert.Equal(["A", "B", "C"], quotes.All().Select(quote => quote.Text));
        Assert.False(quotes.Restore(b.Id));
    }
}
