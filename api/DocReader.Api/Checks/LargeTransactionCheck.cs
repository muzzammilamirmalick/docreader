using System.Globalization;
using DocReader.Api.Models;

namespace DocReader.Api.Checks;

// Flags any single amount above the user's limit. Statement lines are checked
// one by one, and an invoice or receipt counts as one transaction (its total).
public class LargeTransactionCheck : ICheck
{
    private static readonly CultureInfo Canada = new("en-CA");

    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        decimal limit = context.TransactionLimit;

        if (document.Statement is not null)
        {
            foreach (var transaction in document.Statement.Transactions)
            {
                // Use the size of the amount so large withdrawals are caught too.
                decimal size = Math.Abs(transaction.Amount);
                if (size > limit)
                {
                    string what = $"Transaction \"{transaction.Description}\" on {transaction.Date:yyyy-MM-dd}";
                    yield return MakeFlag(what, limit, size);
                }
            }
        }

        decimal? total = document.Invoice?.Total;
        if (total is not null && Math.Abs(total.Value) > limit)
            yield return MakeFlag("Document total", limit, Math.Abs(total.Value));
    }

    private static Flag MakeFlag(string what, decimal limit, decimal size) =>
        new(
            Check: "large-transaction",
            Severity: Severity.Warning,
            Message: $"{what} is over your limit of {limit.ToString("C", Canada)}.",
            Expected: limit,
            Found: size,
            Difference: size - limit);
}
