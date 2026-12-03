using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// One quote on the Quotes page (docs/quotes.md, "The Quotes place"): its words in large type and the
/// author under them. Enter or a click edits it; the menu edits, moves it up or down, or deletes it.
/// </summary>
public sealed partial class QuoteCardViewModel : ObservableObject
{
    private readonly QuotesViewModel page;

    public QuoteCardViewModel(QuotesViewModel page, QuoteItem quote, string maker, bool canMoveUp, bool canMoveDown, string menuName)
    {
        this.page = page;
        Quote = quote;
        Maker = maker;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;
        MenuName = menuName;
    }

    public QuoteItem Quote { get; }

    public string Text => Quote.Text;

    public string Author => Quote.Author ?? string.Empty;

    public bool HasAuthor => Author.Length > 0;

    /// <summary>"by Claude" when Claude added it, else empty.</summary>
    public string Maker { get; }

    public bool HasMaker => Maker.Length > 0;

    public bool CanMoveUp { get; }

    public bool CanMoveDown { get; }

    /// <summary>The "more" button's name: More for Free time is not wasted time.</summary>
    public string MenuName { get; }

    /// <summary>What a screen reader says for the card: the words, then the author.</summary>
    public string CardName => HasAuthor ? Text + ", " + Author : Text;

    [RelayCommand]
    private void Edit() => page.Edit(this);

    [RelayCommand]
    private void MoveUp() => page.Move(this, -1);

    [RelayCommand]
    private void MoveDown() => page.Move(this, 1);

    [RelayCommand]
    private void Delete() => page.AskDelete(this);
}
