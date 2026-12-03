using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalMaker.App.Localization;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// The Quotes page (docs/quotes.md, M11-03): a card per quote in the owner's order, the editor, and
/// Move up, Move down and Delete on each card. Deleting asks first and offers undo for five seconds.
/// </summary>
public sealed partial class QuotesViewModel : ObservableObject
{
    private static readonly TimeSpan UndoFor = TimeSpan.FromSeconds(5);
    private readonly QuoteList quotes;
    private readonly IStrings strings;
    private readonly TimeProvider time;
    private readonly Action<Action> runOnUi;
    private Action? undo;
    private ITimer? undoTimer;

    [ObservableProperty]
    private bool isEmpty;

    [ObservableProperty]
    private bool hasUndo;

    [ObservableProperty]
    private string undoText = string.Empty;

    /// <summary>The quote Delete asks about, or null while nothing is asked.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsConfirmingDelete))]
    private QuoteCardViewModel? deleting;

    public QuotesViewModel(QuoteList quotes, IStrings strings, TimeProvider time, Action<Action> runOnUi)
    {
        this.quotes = quotes;
        this.strings = strings;
        this.time = time;
        this.runOnUi = runOnUi;
        Editor = new QuoteEditorViewModel(quotes, strings);
        quotes.Changed += (_, _) => runOnUi(Refresh);
        Refresh();
    }

    /// <summary>Every quote in the owner's order.</summary>
    public ObservableCollection<QuoteCardViewModel> Cards { get; } = [];

    public QuoteEditorViewModel Editor { get; }

    public bool IsConfirmingDelete => Deleting is not null;

    public void Refresh()
    {
        var all = quotes.All();
        Cards.Clear();
        for (var index = 0; index < all.Count; index++)
        {
            Cards.Add(Card(all[index], index > 0, index < all.Count - 1));
        }

        IsEmpty = all.Count == 0;
    }

    internal void Edit(QuoteCardViewModel card) => Editor.Open(card.Quote);

    /// <summary>Moves a quote one place up (<paramref name="by"/> -1) or down (1).</summary>
    internal void Move(QuoteCardViewModel card, int by) => quotes.Move(card.Quote.Id, by);

    internal void AskDelete(QuoteCardViewModel card) => Deleting = card;

    [RelayCommand]
    private void Add() => Editor.Open(null);

    [RelayCommand]
    private void ConfirmDelete()
    {
        if (Deleting is not { } card)
        {
            return;
        }

        Deleting = null;
        if (quotes.Delete(card.Quote.Id))
        {
            ShowUndo(strings.Get("Quotes.DeletedMessage"), () => quotes.Restore(card.Quote.Id));
        }
    }

    [RelayCommand]
    private void CancelDelete() => Deleting = null;

    [RelayCommand]
    private void Undo()
    {
        var action = undo;
        HideUndo();
        action?.Invoke();
    }

    private QuoteCardViewModel Card(QuoteItem quote, bool canMoveUp, bool canMoveDown) => new(
        this,
        quote,
        quote.MadeBy == ProjectRules.Claude ? strings.Get("Quotes.ByClaude") : string.Empty,
        canMoveUp,
        canMoveDown,
        strings.Get("Quotes.Menu", QuoteText.Short(quote.Text)));

    private void ShowUndo(string text, Action action)
    {
        undoTimer?.Dispose();
        undo = action;
        UndoText = text;
        HasUndo = true;
        undoTimer = time.CreateTimer(_ => runOnUi(HideUndo), null, UndoFor, Timeout.InfiniteTimeSpan);
    }

    private void HideUndo()
    {
        undoTimer?.Dispose();
        undoTimer = null;
        undo = null;
        HasUndo = false;
    }
}
