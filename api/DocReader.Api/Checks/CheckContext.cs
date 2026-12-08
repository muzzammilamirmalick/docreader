namespace DocReader.Api.Checks;

// Everything a check needs to know beyond the document itself.
public record CheckContext
{
    public decimal TransactionLimit { get; init; } = 5000m;

    // Invoice numbers from the user's other documents, mapped to the file they came from.
    // Keys are already normalized with Money.NormalizeInvoiceNumber.
    public IReadOnlyDictionary<string, string> OtherInvoiceNumbers { get; init; } =
        new Dictionary<string, string>();
}
