namespace DocReader.Api.Models;

// Used for both invoices and receipts since they share the same fields.
public record InvoiceData
{
    public string Vendor { get; init; } = "";
    public DateOnly? Date { get; init; }
    public string? InvoiceNumber { get; init; }
    public List<LineItem> LineItems { get; init; } = [];
    public decimal? Subtotal { get; init; }
    public decimal? Tax { get; init; }
    public decimal? Total { get; init; }
}

public record LineItem
{
    public string Description { get; init; } = "";
    public decimal? Quantity { get; init; }
    public decimal? UnitPrice { get; init; }
    public decimal Amount { get; init; }
}
