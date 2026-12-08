using System.Text.Json;
using DocReader.Api.Models;

namespace DocReader.Api.Extraction;

public record ParseResult(DocumentData? Data, string? Problem)
{
    public bool IsValid => Data is not null;
}

// Checks the model's answer against our C# records. Anything that does not fit is rejected.
public static class ExtractionParser
{
    public static ParseResult Parse(string json)
    {
        DocumentData? data;
        try
        {
            data = JsonSerializer.Deserialize<DocumentData>(json, AppJson.Options);
        }
        catch (JsonException ex)
        {
            // ex.Path names the field without repeating its value, so it is safe to log.
            return new ParseResult(null, $"JSON did not match the expected shape at {ex.Path ?? "the start"}.");
        }

        if (data is null)
            return new ParseResult(null, "The answer was empty.");

        return data.Type == DocumentType.BankStatement ? CheckStatement(data) : CheckInvoice(data);
    }

    private static ParseResult CheckInvoice(DocumentData data)
    {
        if (data.Invoice is null)
            return new ParseResult(null, "Invoice fields are missing.");

        if (string.IsNullOrWhiteSpace(data.Invoice.Vendor))
            return new ParseResult(null, "Vendor is missing.");

        // Keep only the part that matches the type.
        return new ParseResult(data with { Statement = null }, null);
    }

    private static ParseResult CheckStatement(DocumentData data)
    {
        if (data.Statement is null)
            return new ParseResult(null, "Statement fields are missing.");

        if (string.IsNullOrWhiteSpace(data.Statement.BankName))
            return new ParseResult(null, "Bank name is missing.");

        return new ParseResult(data with { Invoice = null }, null);
    }
}
