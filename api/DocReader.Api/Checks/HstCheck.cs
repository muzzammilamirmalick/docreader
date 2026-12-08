using DocReader.Api.Models;

namespace DocReader.Api.Checks;

// Ontario HST is 13%. Some purchases are exempt or taxed differently,
// so this is only a warning.
public class HstCheck : ICheck
{
    public const decimal HstRate = 0.13m;

    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        var invoice = document.Invoice;
        if (invoice is null || invoice.Subtotal is null || invoice.Tax is null)
            yield break;

        decimal expectedTax = Money.Round(invoice.Subtotal.Value * HstRate);
        decimal foundTax = invoice.Tax.Value;

        if (!Money.AreEqual(expectedTax, foundTax))
        {
            yield return new Flag(
                Check: "hst",
                Severity: Severity.Warning,
                Message: "Tax is not 13% of the subtotal (Ontario HST).",
                Expected: expectedTax,
                Found: foundTax,
                Difference: foundTax - expectedTax);
        }
    }
}
