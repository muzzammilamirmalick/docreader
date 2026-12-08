namespace DocReader.Api.Models;

// The cleaned up result for one document. Only one of Invoice or Statement is filled in.
public record DocumentData
{
    public DocumentType Type { get; init; }
    public InvoiceData? Invoice { get; init; }
    public StatementData? Statement { get; init; }
}
