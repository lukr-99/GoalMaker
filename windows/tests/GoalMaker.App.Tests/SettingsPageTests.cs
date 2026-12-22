using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using GoalMaker.App.ViewModels;
using GoalMaker.App.Views;
using GoalMaker.Core.Notices;
using GoalMaker.Core.Problems;

namespace GoalMaker.App.Tests;

/// <summary>The Settings page itself: one kit page on screen at a time, Back, the kept scroll and the problems.</summary>
[Collection(nameof(WpfCollection))]
public sealed class SettingsPageTests : IDisposable
{
    private readonly TestPlanner planner = new();
    private readonly ProblemLog problems;

    public SettingsPageTests() => problems = new ProblemLog(planner.Time);

    public void Dispose() => planner.Dispose();

    [Fact]
    public void EveryRowOpensItsPageAndBackReturnsToTheList() => Hosted((page, categories) =>
    {
        foreach (var category in categories.Categories)
        {
            Row(page, category.Id).Command.Execute(category);
            TabOrder.Settle();
            Assert.Equal(category.Id, page.KitPage.Tag);
            Assert.Equal([page.KitPage], OnScreen(page));
            // Its heading says the title, so the card does not say it again.
            Assert.DoesNotContain(Below(page.KitPage).OfType<TextBlock>(), text => text.Name == "PART_Title" && text.IsVisible);

            Click(Below(page).OfType<Button>().Single(button => button.Name == "BackButton"));
            TabOrder.Settle();
            Assert.Null(page.KitPage.Tag);
            Assert.Equal([page.KitPage], OnScreen(page));
        }
    });

    [Fact]
    public void TheListKeepsItsPlaceAndAPageOpensAtItsTop() => Hosted((page, categories) =>
    {
        var list = Scroll(page);
        list.ScrollToVerticalOffset(150);
        TabOrder.Settle();
        Assert.Equal(150, list.VerticalOffset);

        categories.OpenPage(SettingsCategoriesViewModel.Planning);
        TabOrder.Settle();
        Scroll(page).ScrollToVerticalOffset(300);
        TabOrder.Settle();
        Assert.Equal(300, Scroll(page).VerticalOffset);
        categories.BackCommand.Execute(null);
        TabOrder.Settle();
        Assert.Equal(150, Scroll(page).VerticalOffset);

        categories.OpenPage(SettingsCategoriesViewModel.Planning);
        TabOrder.Settle();
        Assert.Equal(0, Scroll(page).VerticalOffset);
    });

    [Fact]
    public void TheKeyboardsAndTheMousesBackReturnToTheList() => Hosted((page, categories) =>
    {
        var source = PresentationSource.FromVisual(page)!;
        foreach (var back in new RoutedEventArgs[]
        {
            new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.BrowserBack) { RoutedEvent = Keyboard.KeyDownEvent },
            new MouseButtonEventArgs(Mouse.PrimaryDevice, 0, MouseButton.XButton1) { RoutedEvent = Mouse.MouseDownEvent },
        })
        {
            categories.OpenPage(SettingsCategoriesViewModel.Data);
            page.KitPage.RaiseEvent(back);
            Assert.Null(categories.Shown);
            Assert.True(back.Handled);
        }

        // On the list Back is not Settings' to take.
        var spare = new KeyEventArgs(Keyboard.PrimaryDevice, source, 0, Key.BrowserBack) { RoutedEvent = Keyboard.KeyDownEvent };
        page.KitPage.RaiseEvent(spare);
        Assert.False(spare.Handled);
    });

    [Fact]
    public void TabReachesEveryRowAndEachIsNamed() => Hosted((page, categories) =>
    {
        var rows = TabOrder.Stops(page).OfType<Button>().Where(button => button.Name == "Row").ToList();

        Assert.Equal(categories.Categories.Select(category => category.AccessibleName), rows.Select(TabOrder.Name));
        Assert.All(rows, row => Assert.True(row.ActualHeight >= 64, AutomationProperties.GetAutomationId(row)));
        // Each takes the whole width of the list, so the rows line up and there is no dead space to miss.
        var list = Below(page.KitPage).OfType<ItemsControl>().Single(items => items.Name == "CategoryList");
        Assert.All(rows, row => Assert.Equal(list.ActualWidth, row.ActualWidth, 1));
    });

    [Fact]
    public void AScreenReaderFindsTheRowsAndOnAPageTheWayBackAndItsCard() => Hosted((page, categories) =>
    {
        Assert.Superset(categories.Categories.Select(category => category.AccessibleName).ToHashSet(), Heard(page).ToHashSet());
        var back = (string)Application.Current.FindResource("Settings.BackToSettings");
        Assert.DoesNotContain(back, Heard(page));

        categories.OpenPage(SettingsCategoriesViewModel.Updates);
        TabOrder.Settle();

        var heard = Heard(page);
        Assert.Contains(back, heard);
        Assert.Contains("Settings.Updates", heard);
    });

    [Fact]
    public void ProblemsAreReadOnTheListAndNotOnAPage() => Hosted((_, categories) =>
    {
        problems.Report(ProblemRules.Sync, null);
        Assert.DoesNotContain(problems.Problems, problem => problem.Unread);

        problems.Clear(ProblemRules.Sync);
        categories.OpenPage(SettingsCategoriesViewModel.Appearance);
        problems.Report(ProblemRules.Sync, null);
        Assert.Contains(problems.Problems, problem => problem.Unread);

        categories.BackCommand.Execute(null);
        Assert.DoesNotContain(problems.Problems, problem => problem.Unread);
    });

    private void Hosted(Action<SettingsPage, SettingsCategoriesViewModel> test) => WpfApp.Run(() =>
    {
        var updates = new TestUpdates();
        var settings = SettingsViewModelTests.Build(planner, planner.Strings, updates.Service, "https://example.com/releases/latest", _ => { });
        var areas = new AreasViewModel(planner.Areas, planner.Tags, planner.Strings, _ => null, action => action());
        var categories = new SettingsCategoriesViewModel(settings, planner.Settings, areas, planner.Strings, () => { });
        var page = new SettingsPage(
            settings,
            new ConnectorViewModel(new PageSnapshots.SnapshotLinks(), "https://example.supabase.co", planner.Strings, _ => { }),
            new ProblemsViewModel(problems, planner.Strings, action => action()),
            new SettingsNoticesViewModel(new NoticeBoard(problems, updates.Service), planner.Strings, action => action()),
            categories,
            areas);
        using HwndSource host = TabOrder.Host(new Frame { Content = page, NavigationUIVisibility = System.Windows.Navigation.NavigationUIVisibility.Hidden }, 700, 600);
        TabOrder.Settle();
        test(page, categories);
    });

    // Every name in the automation tree a screen reader walks, which leaves out what a control does not expose.
    private static List<string> Heard(SettingsPage page)
    {
        static IEnumerable<string> Names(AutomationPeer peer)
        {
            peer.ResetChildrenCache();
            // What is hidden stays in the raw tree, but not among the controls a screen reader is given.
            if (peer.IsControlElement())
            {
                yield return peer.GetName();
            }

            foreach (var name in (peer.GetChildren() ?? []).SelectMany(Names))
            {
                yield return name;
            }
        }

        // A Page has no peer of its own; the frame around it has.
        return [.. Names(UIElementAutomationPeer.CreatePeerForElement((UIElement)PresentationSource.FromVisual(page)!.RootVisual))];
    }

    private static Button Row(SettingsPage page, string id) =>
        Below(page).OfType<Button>().Single(button => AutomationProperties.GetAutomationId(button) == $"settings_cat_{id}");

    private static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));

    private static List<DotNetLib.Tray.SettingsPage> OnScreen(SettingsPage page) =>
        [.. Below(page).OfType<DotNetLib.Tray.SettingsPage>().Where(kit => kit.Visibility == Visibility.Visible)];

    private static ScrollViewer Scroll(SettingsPage page) => (ScrollViewer)page.KitPage.Template.FindName("PART_ScrollViewer", page.KitPage);

    private static IEnumerable<DependencyObject> Below(DependencyObject parent)
    {
        for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            yield return child;
            foreach (var deeper in Below(child))
            {
                yield return deeper;
            }
        }
    }
}
