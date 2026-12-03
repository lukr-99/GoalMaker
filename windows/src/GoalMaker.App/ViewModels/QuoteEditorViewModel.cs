using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using GoalMaker.App.Localization;
using GoalMaker.Core.Planning;

namespace GoalMaker.App.ViewModels;

/// <summary>
/// Adds a quote or edits one (docs/quotes.md): the words, on several lines, are required; the author
/// is not. <see cref="QuoteList"/> trims both and cuts them to their limits as it writes.
/// </summary>
public sealed partial class QuoteEditorViewModel : ObservableObject
{
    private readonly QuoteList quotes;
    private readonly IStrings strings;
    private QuoteItem? editing;

    [ObservableProperty]
    private bool isOpen;

    [ObservableProperty]
    private bool isAdding;

    [ObservableProperty]
    private string heading = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(SaveCommand))]
    private string text = string.Empty;

    [ObservableProperty]
    private string author = string.Empty;

    public QuoteEditorViewModel(QuoteList quotes, IStrings strings)
    {
        this.quotes = quotes;
        this.strings = strings;
    }

    /// <summary>Opens the editor on <paramref name="quote"/>, or blank for a new one.</summary>
    public void Open(QuoteItem? quote)
    {
        editing = quote;
        IsAdding = quote is null;
        Heading = strings.Get(quote is null ? "Quotes.Add" : "Quotes.EditTitle");
        Text = quote?.Text ?? string.Empty;
        Author = quote?.Author ?? string.Empty;
        IsOpen = true;
    }

    /// <summary>Keeps the quote and closes. Null when it could not be saved (blank words, or the quote is gone).</summary>
    public QuoteItem? Keep()
    {
        if (!CanSave())
        {
            return null;
        }

        var draft = new QuoteDraft(Text, Author);
        var quote = editing is null ? quotes.Add(draft) : quotes.Update(editing.Id, draft) ? quotes.Get(editing.Id) : null;
        if (quote is null)
        {
            return null;
        }

        IsOpen = false;
        return quote;
    }

    private bool CanSave() => Text.Trim().Length > 0;

    [RelayCommand(CanExecute = nameof(CanSave))]
    private void Save() => Keep();

    [RelayCommand]
    private void Cancel() => IsOpen = false;
}
