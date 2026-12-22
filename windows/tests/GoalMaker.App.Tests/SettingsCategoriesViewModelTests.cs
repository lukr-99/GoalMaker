using GoalMaker.App.ViewModels;
using GoalMaker.Core.Settings;

namespace GoalMaker.App.Tests;

/// <summary>The list Settings opens on: what each row says, what opens, where Back goes and where Settings lands.</summary>
public sealed class SettingsCategoriesViewModelTests : IDisposable
{
    private readonly TestPlanner planner = new();
    private readonly TestUpdates updates = new();
    private readonly SettingsViewModel page;
    private readonly SettingsCategoriesViewModel categories;
    private int areasOpened;

    public SettingsCategoriesViewModelTests()
    {
        page = SettingsViewModelTests.Build(planner, planner.Strings, updates.Service, "https://example.com/releases/latest", _ => { });
        page.ApplyStoredQuickAddHotkey();
        var areas = new AreasViewModel(planner.Areas, planner.Tags, planner.Strings, _ => null, action => action());
        categories = new SettingsCategoriesViewModel(page, planner.Settings, areas, planner.Strings, () => areasOpened++);
    }

    public void Dispose() => planner.Dispose();

    [Fact]
    public void AReleaseBuildListsEveryCategoryButDeveloper()
    {
        Assert.Equal(
            SettingsCategoriesViewModel.Order.Where(id => id != SettingsCategoriesViewModel.Developer),
            categories.Categories.Select(category => category.Id));
        Assert.All(categories.Categories, category => Assert.NotEmpty(category.Summary));
        Assert.Null(categories.Shown);
    }

    [Fact]
    public void ACategoryOpensAndBackReturnsToTheList()
    {
        Assert.False(categories.BackCommand.CanExecute(null));
        foreach (var category in categories.Categories)
        {
            categories.OpenCommand.Execute(category);
            Assert.Same(category, categories.Shown);
            Assert.True(categories.BackCommand.CanExecute(null));
            categories.BackCommand.Execute(null);
            Assert.Null(categories.Shown);
        }
    }

    [Fact]
    public void APageThisBuildDoesNotHaveOpensTheList()
    {
        categories.OpenPage(SettingsCategoriesViewModel.Updates);
        categories.OpenPage(SettingsCategoriesViewModel.Developer);

        Assert.Null(categories.Shown);
    }

    [Fact]
    public async Task AWaitingUpdateMarksItsRowAndLandsThereUntilSomethingWentWrong()
    {
        Assert.Equal("Settings.Summary.Version(1.0.0)", Summary(SettingsCategoriesViewModel.Updates));
        categories.Land(hasProblems: false);
        Assert.Null(categories.Shown);

        await page.CheckForUpdatesCommand.ExecuteAsync(null);

        Assert.Equal("Settings.Summary.UpdateReady(1.1.0)", Summary(SettingsCategoriesViewModel.Updates));
        Assert.Equal([SettingsCategoriesViewModel.Updates], categories.Categories.Where(category => category.NeedsAttention).Select(category => category.Id));
        categories.Land(hasProblems: false);
        Assert.Equal(SettingsCategoriesViewModel.Updates, categories.Shown?.Id);
        categories.Land(hasProblems: true);
        Assert.Null(categories.Shown);
    }

    [Fact]
    public void BackFromAboutReturnsToItsPageOnce()
    {
        categories.ReturnTo(SettingsCategoriesViewModel.About);

        categories.Land(hasProblems: true);
        Assert.Equal(SettingsCategoriesViewModel.About, categories.Shown?.Id);
        categories.Land(hasProblems: true);
        Assert.Null(categories.Shown);
    }

    [Fact]
    public void AChangedSettingShowsInItsRow()
    {
        page.SelectedMode = page.ModeOptions.First(option => (ThemeMode)option.Value == ThemeMode.Dark);
        page.PlanReminderOn = false;
        page.DialWakeText = "06:30";
        planner.Areas.Create("Health");
        planner.Areas.Create("Work");
        planner.Tags.FindOrCreate("errand");

        // The theme's plain name, not the capitals its card is drawn in.
        Assert.Equal("Settings.Summary.ThemeDark(Track)", Summary(SettingsCategoriesViewModel.Appearance));
        Assert.StartsWith("Settings.Summary.PlanningOff(", Summary(SettingsCategoriesViewModel.Planning), StringComparison.Ordinal);
        Assert.StartsWith("Settings.Summary.DayDial(06:30,", Summary(SettingsCategoriesViewModel.DayDial), StringComparison.Ordinal);
        Assert.Equal("Settings.Summary.Areas(Settings.Summary.AreaCount(2),Settings.Summary.OneTag)", Summary(SettingsCategoriesViewModel.Areas));
    }

    [Fact]
    public void TheQuickAddRowShowsTheShortcutOrThatItIsOff()
    {
        Assert.Equal(page.QuickAddHotkeyText, Summary(SettingsCategoriesViewModel.QuickAdd));

        page.TurnOffQuickAddHotkeyCommand.Execute(null);

        Assert.Equal("Settings.QuickAddOff", Summary(SettingsCategoriesViewModel.QuickAdd));
    }

    [Fact]
    public void AScreenReaderHearsTheTitleAndTheSummary()
    {
        Assert.Equal("Settings.Account, Settings.Summary.SignedIn", categories.Categories[0].AccessibleName);
    }

    [Fact]
    public void TheAreasPageOpensTheFullManager()
    {
        categories.OpenAreasCommand.Execute(null);

        Assert.Equal(1, areasOpened);
    }

    private string Summary(string id) => categories.Categories.Single(category => category.Id == id).Summary;
}
