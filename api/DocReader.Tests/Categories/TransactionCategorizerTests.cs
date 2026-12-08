using DocReader.Api.Categories;
using DocReader.Api.Models;
using DocReader.Tests.Fakes;
using Microsoft.Extensions.Logging.Abstractions;

namespace DocReader.Tests.Categories;

public class TransactionCategorizerTests
{
    private static List<Transaction> Transactions(params string[] descriptions) =>
        descriptions.Select(d => new Transaction { Date = new DateOnly(2026, 4, 1), Description = d, Amount = -10m }).ToList();

    private static TransactionCategorizer Create(FakeAiClient ai) =>
        new(ai, NullLogger<TransactionCategorizer>.Instance);

    [Theory]
    [InlineData("Uber Eats order 1234", "Dining")]
    [InlineData("Uber trip downtown", "Transport")]
    [InlineData("City Hydro monthly", "Utilities")]
    [InlineData("Monthly service fee", "Fees")]
    [InlineData("Payroll Deposit", "Income")]
    public void Keyword_rules_pick_the_right_category(string description, string expected)
    {
        Assert.Equal(expected, KeywordRules.Match(description));
    }

    [Fact]
    public async Task Only_asks_the_model_about_descriptions_the_rules_missed()
    {
        var ai = new FakeAiClient { CategoryAnswer = """{ "categories": ["Entertainment"] }""" };

        var result = await Create(ai).CategorizeAsync(Transactions("Corner Grocery", "Lakeside Bowling"), default);

        Assert.Equal(["Groceries", "Entertainment"], result.Select(t => t.Category));
        Assert.Equal(["Lakeside Bowling"], Assert.Single(ai.SentDescriptions));
    }

    [Fact]
    public async Task Does_not_call_the_model_when_every_rule_matches()
    {
        var ai = new FakeAiClient();

        await Create(ai).CategorizeAsync(Transactions("Corner Grocery", "Netflix"), default);

        Assert.Empty(ai.SentDescriptions);
    }

    [Fact]
    public async Task Unknown_or_broken_answers_fall_back_to_other()
    {
        var ai = new FakeAiClient { CategoryAnswer = """{ "categories": ["Yachts"] }""" };

        var result = await Create(ai).CategorizeAsync(Transactions("Lakeside Bowling"), default);

        Assert.Equal("Other", result[0].Category);
    }
}
