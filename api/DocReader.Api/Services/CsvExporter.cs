using System.Globalization;
using System.Text;
using DocReader.Api.Dtos;
using DocReader.Api.Models;

namespace DocReader.Api.Services;

public static class CsvExporter
{
    public static string History(IEnumerable<DocumentSummary> documents)
    {
        var csv = new StringBuilder();
        csv.AppendLine("Id,File,Type,Name,Date,Total,Flags,Uploaded");

        foreach (var d in documents)
        {
            AppendRow(csv,
                d.Id.ToString(CultureInfo.InvariantCulture),
                Text(d.FileName),
                d.Type.ToString(),
                Text(d.Label),
                Date(d.DocumentDate),
                Amount(d.Total),
                d.FlagCount.ToString(CultureInfo.InvariantCulture),
                d.UploadedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        }

        return csv.ToString();
    }

    // Line items for an invoice or receipt, transactions for a statement.
    public static string Document(DocumentData data)
    {
        var csv = new StringBuilder();

        if (data.Statement is not null)
        {
            csv.AppendLine("Date,Description,Category,Amount");
            foreach (var t in data.Statement.Transactions)
                AppendRow(csv, Date(t.Date), Text(t.Description), Text(t.Category ?? ""), Amount(t.Amount));
        }
        else if (data.Invoice is not null)
        {
            csv.AppendLine("Description,Quantity,Unit price,Amount");
            foreach (var item in data.Invoice.LineItems)
                AppendRow(csv, Text(item.Description), Amount(item.Quantity), Amount(item.UnitPrice), Amount(item.Amount));
        }

        return csv.ToString();
    }

    private static void AppendRow(StringBuilder csv, params string[] cells) =>
        csv.AppendLine(string.Join(",", cells));

    private static string Amount(decimal? value) =>
        value?.ToString("0.00##", CultureInfo.InvariantCulture) ?? "";

    private static string Date(DateOnly? value) =>
        value?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) ?? "";

    // Quotes text so commas and quotes are safe, and stops spreadsheet apps from
    // running text that starts with = + - @ as a formula (CSV injection).
    public static string Text(string value)
    {
        if (value.Length > 0 && "=+-@\t\r".Contains(value[0]))
            value = "'" + value;

        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
