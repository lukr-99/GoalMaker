using System.Windows.Threading;
using GoalMaker.App.ViewModels;

namespace GoalMaker.App.Views;

/// <summary>
/// The Quotes page. Behavior is in <see cref="QuotesViewModel"/>; the page only moves the keyboard
/// into the editor and the delete question when they open.
/// </summary>
public partial class QuotesPage
{
    public QuotesPage(QuotesViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
        Loaded += (_, _) => viewModel.Refresh();
        viewModel.Editor.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(QuoteEditorViewModel.IsOpen) && viewModel.Editor.IsOpen)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () => WordsBox.Focus());
            }
        };
        // Cancel takes the keyboard, so Enter never deletes by accident.
        viewModel.PropertyChanged += (_, change) =>
        {
            if (change.PropertyName == nameof(QuotesViewModel.IsConfirmingDelete) && viewModel.IsConfirmingDelete)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Input, () => CancelDelete.Focus());
            }
        };
    }
}
