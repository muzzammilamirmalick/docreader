using DocReader.Api.Models;

namespace DocReader.Api.Checks;

public class BalanceCheck : ICheck
{
    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        var statement = document.Statement;
        if (statement is null)
            yield break;

        decimal expectedClosing = statement.OpeningBalance + statement.Transactions.Sum(t => t.Amount);
        decimal foundClosing = statement.ClosingBalance;

        if (!Money.AreEqual(expectedClosing, foundClosing))
        {
            yield return new Flag(
                Check: "balance",
                Severity: Severity.Error,
                Message: "Opening balance plus transactions does not equal the closing balance.",
                Expected: expectedClosing,
                Found: foundClosing,
                Difference: foundClosing - expectedClosing);
        }
    }
}
