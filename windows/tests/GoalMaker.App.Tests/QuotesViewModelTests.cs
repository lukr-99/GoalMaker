using GoalMaker.App.ViewModels;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.Tests;

/// <summary>The Quotes page over a real replica: adding, editing, moving, deleting with undo (M11-03).</summary>
public sealed class QuotesViewModelTests : IDisposable
{
    private readonly TestPlanner planner = new();

    public void Dispose() => planner.Dispose();

    private QuotesViewModel Page() => new(planner.Quotes, planner.Strings, planner.Time, action => action());

    [Fact]
    public void WithNoQuotesThePageIsEmpty()
    {
        var page = Page();

        Assert.True(page.IsEmpty);
        Assert.Empty(page.Cards);
    }

    [Fact]
    public void NewQuoteKeepsTheWordsOnSeveralLinesAndTheAuthor()
    {
        var page = Page();
        page.AddCommand.Execute(null);
        var editor = page.Editor;
        Assert.True(editor.IsOpen);
        Assert.True(editor.IsAdding);
        Assert.Equal("Quotes.Add", editor.Heading);
        Assert.False(editor.SaveCommand.CanExecute(null));

        editor.Text = "  \n ";
        Assert.False(editor.SaveCommand.CanExecute(null));
        editor.Text = " Free time\nis not wasted time ";
        editor.Author = " A friend ";
        Assert.True(editor.SaveCommand.CanExecute(null));
        editor.SaveCommand.Execute(null);

        Assert.False(editor.IsOpen);
        var quote = Assert.Single(planner.Quotes.All());
        Assert.Equal("Free time\nis not wasted time", quote.Text);
        Assert.Equal("A friend", quote.Author);
        Assert.Equal(ProjectRules.Owner, quote.MadeBy);
        Assert.False(page.IsEmpty);
        var card = Assert.Single(page.Cards);
        Assert.Equal("Free time\nis not wasted time", card.Text);
        Assert.Equal("A friend", card.Author);
        Assert.True(card.HasAuthor);
        Assert.False(card.HasMaker);
        Assert.Equal("Free time\nis not wasted time, A friend", card.CardName);
        Assert.Equal("Quotes.Menu(Free time is not wasted time)", card.MenuName);
    }

    [Fact]
    public void NewQuoteWithoutAnAuthorHasNone()
    {
        var page = Page();
        page.AddCommand.Execute(null);
        page.Editor.Text = "Keep going";
        page.Editor.Author = "   ";

        page.Editor.SaveCommand.Execute(null);

        Assert.Null(planner.Quotes.All().Single().Author);
        Assert.False(page.Cards.Single().HasAuthor);
        Assert.Equal("Keep going", page.Cards.Single().CardName);
    }

    [Fact]
    public void EditOpensOnTheQuoteAndSavesItsNewWords()
    {
        var quote = planner.Quotes.Add(new QuoteDraft("Free time is wasted", "Someone"))!;
        var page = Page();

        page.Cards[0].EditCommand.Execute(null);
        var editor = page.Editor;
        Assert.True(editor.IsOpen);
        Assert.False(editor.IsAdding);
        Assert.Equal("Quotes.EditTitle", editor.Heading);
        Assert.Equal("Free time is wasted", editor.Text);
        Assert.Equal("Someone", editor.Author);

        editor.Text = "Free time is not wasted time";
        editor.Author = string.Empty;
        editor.SaveCommand.Execute(null);

        Assert.False(editor.IsOpen);
        var edited = planner.Quotes.Get(quote.Id)!;
        Assert.Equal("Free time is not wasted time", edited.Text);
        Assert.Null(edited.Author);
        Assert.Single(planner.Quotes.All());
        Assert.Equal("Free time is not wasted time", page.Cards.Single().Text);
    }

    [Fact]
    public void CancelKeepsTheQuoteAsItWas()
    {
        planner.Quotes.Add(new QuoteDraft("Keep going"));
        var page = Page();

        page.Cards[0].EditCommand.Execute(null);
        page.Editor.Text = "Something else";
        page.Editor.CancelCommand.Execute(null);

        Assert.False(page.Editor.IsOpen);
        Assert.Equal("Keep going", planner.Quotes.All().Single().Text);
    }

    [Fact]
    public void MoveUpAndMoveDownSwapNeighboursAndTheEndsCannotMoveOut()
    {
        var a = planner.Quotes.Add(new QuoteDraft("A"))!;
        var b = planner.Quotes.Add(new QuoteDraft("B"))!;
        var c = planner.Quotes.Add(new QuoteDraft("C"))!;
        var page = Page();
        Assert.False(page.Cards[0].CanMoveUp);
        Assert.True(page.Cards[0].CanMoveDown);
        Assert.True(page.Cards[1].CanMoveUp);
        Assert.True(page.Cards[1].CanMoveDown);
        Assert.False(page.Cards[2].CanMoveDown);

        page.Cards[2].MoveUpCommand.Execute(null);

        Assert.Equal([a.Id, c.Id, b.Id], planner.Quotes.All().Select(quote => quote.Id));
        Assert.Equal(["A", "C", "B"], page.Cards.Select(card => card.Text));

        page.Cards[0].MoveDownCommand.Execute(null);

        Assert.Equal(["C", "A", "B"], page.Cards.Select(card => card.Text));
        Assert.False(page.Cards[0].CanMoveUp);
        Assert.False(page.Cards[2].CanMoveDown);
    }

    [Fact]
    public void DeletingAsksFirstAndUndoBringsItBackInItsPlace()
    {
        planner.Quotes.Add(new QuoteDraft("A"));
        var b = planner.Quotes.Add(new QuoteDraft("B"))!;
        planner.Quotes.Add(new QuoteDraft("C"));
        var page = Page();

        page.Cards[1].DeleteCommand.Execute(null);
        Assert.True(page.IsConfirmingDelete);
        Assert.Equal("B", page.Deleting!.Text);
        page.CancelDeleteCommand.Execute(null);
        Assert.False(page.IsConfirmingDelete);
        Assert.NotNull(planner.Quotes.Get(b.Id));

        page.Cards[1].DeleteCommand.Execute(null);
        page.ConfirmDeleteCommand.Execute(null);

        Assert.False(page.IsConfirmingDelete);
        Assert.Null(planner.Quotes.Get(b.Id));
        Assert.Equal(["A", "C"], page.Cards.Select(card => card.Text));
        Assert.True(page.HasUndo);
        Assert.Equal("Quotes.DeletedMessage", page.UndoText);

        page.UndoCommand.Execute(null);

        Assert.False(page.HasUndo);
        Assert.Equal(["A", "B", "C"], page.Cards.Select(card => card.Text));
        Assert.NotNull(planner.Quotes.Get(b.Id));
    }

    [Fact]
    public void UndoGoesAfterFiveSeconds()
    {
        var quote = planner.Quotes.Add(new QuoteDraft("Keep going"))!;
        var page = Page();
        page.Cards[0].DeleteCommand.Execute(null);
        page.ConfirmDeleteCommand.Execute(null);
        Assert.True(page.HasUndo);

        planner.Time.Advance(TimeSpan.FromSeconds(5));

        Assert.False(page.HasUndo);
        page.UndoCommand.Execute(null);
        Assert.Null(planner.Quotes.Get(quote.Id));
    }

    [Fact]
    public void AQuoteClaudeAddedSaysSo()
    {
        var quote = planner.Quotes.Add(new QuoteDraft("Small steps"))!;
        // Claude added it through the connector, and that is how it arrives from the server.
        var row = planner.Replica.Get("quotes", quote.Id)!;
        row["made_by"] = ProjectRules.Claude;
        planner.Replica.Put("quotes", row);

        var card = Page().Cards.Single();

        Assert.True(card.HasMaker);
        Assert.Equal("Quotes.ByClaude", card.Maker);
    }

    [Fact]
    public void AChangeFromElsewhereShowsAtOnce()
    {
        var page = Page();

        planner.Quotes.Add(new QuoteDraft("Keep going"));

        Assert.False(page.IsEmpty);
        Assert.Equal(["Keep going"], page.Cards.Select(card => card.Text));
    }

    [Theory]
    [InlineData("Keep going", "Keep going")]
    [InlineData("Free time\nis   not wasted time", "Free time is not wasted time")]
    [InlineData(
        "You do not rise to the level of your goals, you fall to the level of your systems",
        "You do not rise to the level of your goals, you fall to the…")]
    public void TheShortLineIsOneLineCutAtAWord(string words, string expected) =>
        Assert.Equal(expected, QuoteText.Short(words));
}
