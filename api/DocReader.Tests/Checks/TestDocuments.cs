using DocReader.Api.Models;

namespace DocReader.Tests.Checks;

// Small builders so each test only spells out the numbers it cares about.
public static class TestDocuments
{
    public static DocumentData Invoice(
        decimal? subtotal = 100m,
        decimal? tax = 13m,
        decimal? total = 113m,
        string? invoiceNumber = "INV-001",
        params decimal[] lineAmounts)
    {
        var items = lineAmounts
            .Select((amount, i) => new LineItem { Description = $"Item {i + 1}", Amount = amount })
            .ToList();

        return new DocumentData
        {
            Type = DocumentType.Invoice,
            Invoice = new InvoiceData
            {
                Vendor = "Maplewood Paper Co.",
                Date = new DateOnly(2026, 3, 14),
                InvoiceNumber = invoiceNumber,
                LineItems = items,
                Subtotal = subtotal,
                Tax = tax,
                Total = total
            }
        };
    }

    public static DocumentData Statement(decimal opening, decimal closing, params decimal[] amounts)
    {
        var transactions = amounts
            .Select((amount, i) => new Transaction
            {
                Date = new DateOnly(2026, 4, i + 1),
                Description = $"Transaction {i + 1}",
                Amount = amount
            })
            .ToList();

        return new DocumentData
        {
            Type = DocumentType.BankStatement,
            Statement = new StatementData
            {
                BankName = "Northern Lakes Credit Union",
                OpeningBalance = opening,
                ClosingBalance = closing,
                Transactions = transactions
            }
        };
    }
}
