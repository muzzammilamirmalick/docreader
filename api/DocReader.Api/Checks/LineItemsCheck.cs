using DocReader.Api.Models;

namespace DocReader.Api.Checks;

public class LineItemsCheck : ICheck
{
    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        var invoice = document.Invoice;
        if (invoice is null || invoice.Subtotal is null || invoice.LineItems.Count == 0)
            yield break;

        decimal lineTotal = invoice.LineItems.Sum(item => item.Amount);
        decimal subtotal = invoice.Subtotal.Value;

        if (!Money.AreEqual(lineTotal, subtotal))
        {
            yield return new Flag(
                Check: "line-items",
                Severity: Severity.Error,
                Message: "Line items do not add up to the subtotal.",
                Expected: lineTotal,
                Found: subtotal,
                Difference: subtotal - lineTotal);
        }
    }
}
