using System.Text.Json;
using GoalMaker.Core.Planning;

namespace GoalMaker.Core.Tests.Planning;

/// <summary>contracts/vectors/quotes.json, the same file the Android tests and the connector read.</summary>
public sealed class QuoteRulesContractTests
{
    private readonly JsonElement vectors = ContractFiles.Load("vectors/quotes.json").RootElement;

    [Fact]
    public void TheLimitsAreTheContracts()
    {
        var limits = vectors.GetProperty("limits");
        Assert.Equal(QuoteRules.MaxText, limits.GetProperty("text").GetInt32());
        Assert.Equal(QuoteRules.MaxAuthor, limits.GetProperty("author").GetInt32());
    }

    [Fact]
    public void EveryClean()
    {
        foreach (var testCase in Cases("clean"))
        {
            var expect = testCase.GetProperty("expect");
            var expected = expect.ValueKind == JsonValueKind.Null
                ? null
                : new QuoteDraft(Text(expect, "text")!, Text(expect, "author"));
            var actual = QuoteRules.Clean(Text(testCase, "text"), Text(testCase, "author"));
            Assert.True(expected == actual, $"{Name(testCase)}: expected {expected}, got {actual}");
        }
    }

    [Fact]
    public void EveryOrder()
    {
        foreach (var testCase in Cases("order"))
        {
            var expected = testCase.GetProperty("expect").EnumerateArray().Select(id => id.GetString()!).ToList();
            var quotes = testCase.GetProperty("quotes").EnumerateArray().Select(quote => new QuoteItem(
                quote.GetProperty("id").GetString()!,
                "Words",
                Position: quote.GetProperty("position").GetDouble(),
                CreatedAt: quote.GetProperty("createdAt").GetString()!));
            Assert.True(expected.SequenceEqual(QuoteRules.Order(quotes).Select(quote => quote.Id)), Name(testCase));
        }
    }

    [Fact]
    public void EverySame()
    {
        foreach (var testCase in Cases("same"))
        {
            var expected = testCase.GetProperty("expect").GetBoolean();
            Assert.True(expected == QuoteRules.Same(Text(testCase, "a"), Text(testCase, "b")), Name(testCase));
            Assert.True(expected == QuoteRules.Same(Text(testCase, "b"), Text(testCase, "a")), Name(testCase) + ", the other way round");
        }
    }

    private static string Name(JsonElement testCase) => testCase.GetProperty("name").GetString()!;

    private static string? Text(JsonElement value, string name) =>
        value.GetProperty(name) is { ValueKind: JsonValueKind.String } text ? text.GetString() : null;

    private IEnumerable<JsonElement> Cases(string name) => vectors.GetProperty(name).EnumerateArray();
}
