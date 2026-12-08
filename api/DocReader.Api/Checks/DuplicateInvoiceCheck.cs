using DocReader.Api.Models;

namespace DocReader.Api.Checks;

public class DuplicateInvoiceCheck : ICheck
{
    public IEnumerable<Flag> Run(DocumentData document, CheckContext context)
    {
        string? number = document.Invoice?.InvoiceNumber;
        if (string.IsNullOrWhiteSpace(number))
            yield break;

        string key = Money.NormalizeInvoiceNumber(number);
        if (context.OtherInvoiceNumbers.TryGetValue(key, out string? otherFile))
        {
            yield return new Flag(
                Check: "duplicate-invoice",
                Severity: Severity.Error,
                Message: $"Invoice number {number.Trim()} was already uploaded in \"{otherFile}\".");
        }
    }
}
