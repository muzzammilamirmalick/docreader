using System.Text.RegularExpressions;

namespace DocReader.Api.Categories;

// Simple keyword rules. They are free, fast and easy to explain,
// so they run first and the model only sees what they miss.
public static class KeywordRules
{
    public const string Other = "Other";

    public static readonly IReadOnlyList<string> Categories =
    [
        "Groceries", "Dining", "Transport", "Housing", "Utilities", "Health",
        "Shopping", "Entertainment", "Income", "Transfers", "Fees", Other
    ];

    // Order matters: the first rule that matches wins. Dining comes before Transport
    // so "Uber Eats" is not counted as a ride, and Utilities comes before Transport
    // so a "gas bill" is not counted as fuel.
    private static readonly (string Category, string[] Keywords)[] Rules =
    [
        ("Income", ["payroll", "salary", "direct deposit", "pay deposit"]),
        ("Transfers", ["transfer", "e-transfer", "etransfer", "interac"]),
        ("Fees", ["fee", "service charge", "overdraft", "nsf", "interest charge"]),
        ("Dining", ["restaurant", "cafe", "coffee", "pizza", "sushi", "grill", "bistro", "uber eats", "doordash", "skip the dishes"]),
        ("Groceries", ["grocery", "groceries", "supermarket", "market", "foods", "bakery"]),
        ("Utilities", ["hydro", "electric", "water", "internet", "phone", "mobile", "wireless", "gas bill"]),
        ("Transport", ["uber", "lyft", "taxi", "transit", "presto", "parking", "gas", "fuel"]),
        ("Housing", ["rent", "mortgage", "property tax"]),
        ("Health", ["pharmacy", "drug", "dental", "dentist", "clinic", "physio"]),
        ("Entertainment", ["netflix", "spotify", "cinema", "movie", "theatre", "concert", "streaming"]),
        ("Shopping", ["store", "shop", "outlet", "mall", "online order"])
    ];

    // Returns null when no rule matches.
    public static string? Match(string description)
    {
        foreach (var (category, keywords) in Rules)
        {
            foreach (string keyword in keywords)
            {
                // Whole words only, so "gas" does not match "Las Vegas".
                string pattern = $@"\b{Regex.Escape(keyword)}\b";
                if (Regex.IsMatch(description, pattern, RegexOptions.IgnoreCase))
                    return category;
            }
        }

        return null;
    }
}
