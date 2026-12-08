using System.Text.Json;
using DocReader.Api.Ai;
using DocReader.Api.Extraction;
using DocReader.Api.Models;
using DocReader.Api.Services;

namespace DocReader.Api.Categories;

public class TransactionCategorizer(IAiClient ai, ILogger<TransactionCategorizer> logger) : ITransactionCategorizer
{
    public async Task<List<Transaction>> CategorizeAsync(List<Transaction> transactions, CancellationToken cancellationToken)
    {
        var categories = new Dictionary<string, string>();

        foreach (var t in transactions)
        {
            string? match = KeywordRules.Match(t.Description);
            if (match is not null)
                categories[t.Description] = match;
        }

        var unmatched = transactions
            .Select(t => t.Description)
            .Where(d => !categories.ContainsKey(d))
            .Distinct()
            .ToList();

        if (unmatched.Count > 0)
        {
            var fromModel = await AskModelAsync(unmatched, cancellationToken);
            for (int i = 0; i < unmatched.Count; i++)
                categories[unmatched[i]] = fromModel[i];
        }

        return transactions
            .Select(t => t with { Category = categories[t.Description] })
            .ToList();
    }

    // Categories are nice to have, so if the model fails we fall back to "Other"
    // instead of failing the whole upload.
    private async Task<List<string>> AskModelAsync(List<string> descriptions, CancellationToken cancellationToken)
    {
        var fallback = descriptions.Select(_ => KeywordRules.Other).ToList();

        try
        {
            var masked = descriptions.Select(TextCleaner.MaskAccountNumbers).ToList();
            string json = await ai.CategorizeAsync(masked, KeywordRules.Categories, cancellationToken);
            var answer = JsonSerializer.Deserialize<CategoryAnswer>(json, AppJson.Options);

            if (answer is null || answer.Categories.Count != descriptions.Count)
                return fallback;

            // Never trust a category that is not on our list.
            return answer.Categories
                .Select(c => KeywordRules.Categories.Contains(c) ? c : KeywordRules.Other)
                .ToList();
        }
        catch (Exception ex) when (ex is AiException or JsonException)
        {
            logger.LogWarning("Category lookup failed, using Other: {Reason}", ex.Message);
            return fallback;
        }
    }

    private record CategoryAnswer(List<string> Categories);
}
