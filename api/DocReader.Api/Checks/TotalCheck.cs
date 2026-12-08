using DocReader.Api.Models;

namespace DocReader.Api.Checks;

public class TotalCheck : ICheck
{
    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        var invoice = document.Invoice;
        if (invoice is null || invoice.Subtotal is null || invoice.Total is null)
            yield break;

        // A missing tax line means no tax was charged.
        decimal expectedTotal = invoice.Subtotal.Value + (invoice.Tax ?? 0m);
        decimal foundTotal = invoice.Total.Value;

        if (!Money.AreEqual(expectedTotal, foundTotal))
        {
            yield return new Flag(
                Check: "total",
                Severity: Severity.Error,
                Message: "Subtotal plus tax does not equal the total.",
                Expected: expectedTotal,
                Found: foundTotal,
                Difference: foundTotal - expectedTotal);
        }
    }
}
