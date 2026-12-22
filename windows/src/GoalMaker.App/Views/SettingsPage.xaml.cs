using System.ComponentModel;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using GoalMaker.App.ViewModels;

namespace GoalMaker.App.Views;

/// <summary>
/// Settings on the dotnetlib settings kit: a list of categories and a kit page for each, one on screen at
/// a time. All behavior is in <see cref="SettingsViewModel"/> and, for the list and what is open, the
/// banner, the problems, Areas and tags and the Claude connector, <see cref="SettingsCategoriesViewModel"/>,
/// <see cref="SettingsNoticesViewModel"/>, <see cref="ProblemsViewModel"/>, <see cref="AreasViewModel"/> and
/// <see cref="ConnectorViewModel"/>. This hands each part its view model, swaps the pages, moves the
/// keyboard focus with them, takes the ways back, and reads the keys for the quick-add shortcut.
/// </summary>
public partial class SettingsPage
{
    private readonly SettingsViewModel viewModel;
    private readonly SettingsCategoriesViewModel categories;
    private readonly ProblemsViewModel problems;
    private readonly Dictionary<string, DotNetLib.Tray.SettingsPage> pages;
    private SettingsCategoryViewModel? onScreen;

    public SettingsPage(
        SettingsViewModel viewModel,
        ConnectorViewModel connector,
        ProblemsViewModel problems,
        SettingsNoticesViewModel notices,
        SettingsCategoriesViewModel categories,
        AreasViewModel areas,
        Action<Window>? prepareConfirm = null)
    {
        InitializeComponent();
        this.viewModel = viewModel;
        this.categories = categories;
        this.problems = problems;
        DataContext = viewModel;
        ProblemsSection.DataContext = problems;
        NoticeBanner.DataContext = notices;
        CategoryList.DataContext = categories;
        ClaudeSection.DataContext = connector;
        AreasSection.DataContext = areas;
        OpenAreasRow.DataContext = categories;
        pages = Pages.Children.OfType<DotNetLib.Tray.SettingsPage>().Where(page => page.Tag is string).ToDictionary(page => (string)page.Tag);
        // The danger row's confirmation wears the app's body font, as its other windows do.
        SignOutAnywayRow.PrepareConfirm = prepareConfirm;

        // A banner button installs the update, or opens the page that helps with the problem.
        notices.ActRequested += (_, notice) =>
        {
            if (NoticeCopy.Page(notice) is { } page)
            {
                categories.OpenPage(page);
            }
            else if (notice is GoalMaker.Core.Notices.Notice.ProblemWaiting)
            {
                categories.OpenPage(null);
                Kit.JumpTo(ProblemsSection.SectionId);
            }
            else if (viewModel.InstallUpdateCommand.CanExecute(null))
            {
                viewModel.InstallUpdateCommand.Execute(null);
            }
        };

        categories.PropertyChanged += OnCategoriesChanged;
        ShowOpenPage();
        Loaded += async (_, _) =>
        {
            categories.Land(problems.HasProblems);
            await connector.RefreshAsync();
        };
        IsVisibleChanged += (_, _) => ReadProblems();
        KeyDown += OnKeyDown;
        MouseDown += OnMouseDown;
    }

    /// <summary>The kit page on screen, for tests and snapshots.</summary>
    public DotNetLib.Tray.SettingsPage KitPage => onScreen is null ? Kit : pages[onScreen.Id];

    private void OnCategoriesChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(SettingsCategoriesViewModel.Shown))
        {
            ShowOpenPage();
        }
    }

    // Swaps the page on screen for the open one. The list keeps its scroll; a page opens at its top. The
    // focus goes along when it was in here: onto Back, and on the way back onto the row that was opened.
    private void ShowOpenPage()
    {
        var left = onScreen;
        var hadFocus = IsKeyboardFocusWithin;
        KitPage.Visibility = Visibility.Collapsed;
        onScreen = categories.Shown;
        KitPage.Visibility = Visibility.Visible;
        BackStrip.DataContext = KitPage;
        BackStrip.Visibility = onScreen is null ? Visibility.Collapsed : Visibility.Visible;
        if (onScreen is not null)
        {
            HideCardTitle(KitPage, onScreen.Title);
            KitPage.ApplyTemplate();
            (KitPage.Template?.FindName("PART_ScrollViewer", KitPage) as ScrollViewer)?.ScrollToTop();
        }

        ReadProblems();
        if (hadFocus)
        {
            Dispatcher.BeginInvoke(DispatcherPriority.Loaded, () => FocusAfter(left));
        }
    }

    private void FocusAfter(SettingsCategoryViewModel? left)
    {
        if (onScreen is not null)
        {
            BackButton.Focus();
        }
        else if (left is not null && CategoryList.ItemContainerGenerator.ContainerFromItem(left) is UIElement row)
        {
            row.MoveFocus(new TraversalRequest(FocusNavigationDirection.First));
        }
    }

    // A page's heading already says what its one card would, so the card says it to screen readers only.
    private static void HideCardTitle(DotNetLib.Tray.SettingsPage page, string name)
    {
        foreach (var card in page.Items.OfType<DotNetLib.Tray.SettingsSection>())
        {
            AutomationProperties.SetName(card, name);
            card.ApplyTemplate();
            if (card.Template?.FindName("PART_Title", card) is UIElement title)
            {
                title.Visibility = Visibility.Collapsed;
            }
        }
    }

    // Seeing the list is reading the problems, so the mark on the item goes and stays off while the list is
    // on screen (docs/problems.md). A window hidden to the tray is nobody watching.
    private void ReadProblems()
    {
        if (IsVisible && onScreen is null)
        {
            problems.Open();
        }
        else
        {
            problems.Close();
        }
    }

    private void OnBackToSettings(object sender, RoutedEventArgs e) => GoBack(e);

    // Alt+Left and a keyboard's Back key. They bubble, so the shortcut box keeps the keys pressed in it.
    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.BrowserBack || (e.Key == Key.System && e.SystemKey == Key.Left && Keyboard.Modifiers == ModifierKeys.Alt))
        {
            GoBack(e);
        }
    }

    private void OnMouseDown(object sender, MouseButtonEventArgs e)
    {
        if (e.ChangedButton == MouseButton.XButton1)
        {
            GoBack(e);
        }
    }

    private void GoBack(RoutedEventArgs e)
    {
        if (categories.BackCommand.CanExecute(null))
        {
            categories.BackCommand.Execute(null);
            e.Handled = true;
        }
    }

    // Keys pressed together in the shortcut box become the shortcut; Tab still moves on.
    private void OnQuickAddShortcutKeyDown(object sender, KeyEventArgs e)
    {
        var key = e.Key == Key.System ? e.SystemKey : e.Key;
        if (key == Key.Tab && Keyboard.Modifiers is ModifierKeys.None or ModifierKeys.Shift)
        {
            return;
        }

        var modifiers = Keyboard.Modifiers;
        if (Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin))
        {
            modifiers |= ModifierKeys.Windows;
        }

        if (viewModel.RecordQuickAddHotkey(modifiers, key))
        {
            QuickAddRow.ShowSaved();
        }

        e.Handled = true;
    }
}
