using System.IO;
using System.Text.Json;
using System.Xml.Linq;
using DotNetLib.Tray;
using GoalMaker.App.ViewModels;

namespace GoalMaker.App.Tests;

/// <summary>
/// contracts/vectors/settings.json, which the phone's SettingsPageRulesContractTest reads too: the
/// categories and their order, which page shows, Back, where Settings lands and the Saved mark.
/// </summary>
public sealed class SettingsPageRulesContractTests
{
    private static readonly JsonElement Vector = Load();

    [Fact]
    public void TheCategoriesFollowTheContractsOrderAndEachHasAPageWithOneCard()
    {
        var contract = Vector.GetProperty("order").EnumerateArray().Select(id => id.GetString()!).ToList();

        Assert.Equal(contract, SettingsCategoriesViewModel.Order);
        var pages = Pages();
        Assert.Equal(contract, pages.Select(page => (string)page.Attribute("Tag")!));
        Assert.All(pages, page => Assert.Equal(
            [(string)page.Attribute("Tag")!],
            page.Elements().Where(element => element.Name.LocalName == "SettingsSection").Select(element => (string)element.Attribute("SectionId")!)));
    }

    // The PC shows the list or a page, never both, so the side by side cases are the phone's.
    [Fact]
    public void TheOpenCategoryShowsOrTheList()
    {
        foreach (var check in OneAtATime("shownPage"))
        {
            var categories = check.GetProperty("categories").EnumerateArray().Select(id => id.GetString()!).ToList();
            Assert.True(Text(check, "expect") == SettingsPageRules.ShownPage(Text(check, "open"), categories), Name(check));
        }
    }

    [Fact]
    public void BackReturnsToTheListFromAPageOnly()
    {
        foreach (var check in OneAtATime("backCloses"))
        {
            Assert.True(check.GetProperty("expect").GetBoolean() == SettingsPageRules.BackCloses(Text(check, "shown")), Name(check));
        }
    }

    [Fact]
    public void SettingsLandsOnUpdatesOnlyWhenTheMarkStandsForOne()
    {
        foreach (var check in Vector.GetProperty("landing").EnumerateArray())
        {
            var landing = SettingsPageRules.Landing(check.GetProperty("problems").GetBoolean(), check.GetProperty("update").GetBoolean());
            Assert.True(Text(check, "expect") == landing, Name(check));
        }
    }

    [Fact]
    public void SavedFadesInHoldsAndFadesOut()
    {
        var saved = Vector.GetProperty("saved");

        Assert.Equal(saved.GetProperty("in").GetDouble(), SettingsMotion.SavedIn.TotalMilliseconds);
        Assert.Equal(saved.GetProperty("hold").GetDouble(), SettingsMotion.SavedHold.TotalMilliseconds);
        Assert.Equal(saved.GetProperty("out").GetDouble(), SettingsMotion.SavedOut.TotalMilliseconds);
    }

    private static List<JsonElement> OneAtATime(string name)
    {
        List<JsonElement> checks = [.. Vector.GetProperty(name).EnumerateArray().Where(check => !check.GetProperty("sideBySide").GetBoolean())];
        Assert.NotEmpty(checks);
        return checks;
    }

    private static string? Text(JsonElement check, string name) =>
        check.GetProperty(name).ValueKind == JsonValueKind.Null ? null : check.GetProperty(name).GetString();

    private static string Name(JsonElement check) => check.GetProperty("name").GetString()!;

    // The category pages in SettingsPage.xaml, by their Tag, in the order they are written.
    private static List<XElement> Pages()
    {
        var page = XDocument.Load(Path.Combine(Root(), "windows", "src", "GoalMaker.App", "Views", "SettingsPage.xaml"));
        return [.. page.Descendants().Where(element => element.Name.LocalName == "SettingsPage" && element.Attribute("Tag") is not null)];
    }

    private static JsonElement Load()
    {
        using var document = JsonDocument.Parse(File.ReadAllBytes(Path.Combine(Root(), "contracts", "vectors", "settings.json")));
        return document.RootElement.Clone();
    }

    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "contracts")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName ?? throw new DirectoryNotFoundException("contracts/ not found above " + AppContext.BaseDirectory);
    }
}
